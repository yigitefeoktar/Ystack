using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;

internal sealed class Auth : IDisposable
{
    private readonly string dataDirectory;
    private readonly object sync = new object();
    private readonly UTF8Encoding utf8 = new UTF8Encoding(false);
    private Process worker;
    private TaskCompletionSource<Dictionary<string, object>> pending;
    private int requestId;
    private Task warmup;

    internal Auth(string dataDirectory) { this.dataDirectory = dataDirectory; }

    internal void Prewarm()
    {
        if (warmup == null) warmup = WarmAsync();
    }

    private async Task WarmAsync()
    {
        try { await SendCoreAsync("warmup", null, null, CancellationToken.None); }
        catch (EditError) { } // A shortcut or Settings will report an actionable error.
    }

    private void Start()
    {
        var directory = AppDomain.CurrentDomain.BaseDirectory;
        var node = Path.Combine(directory, "node.exe");
        var script = Path.Combine(directory, "auth", "worker.mjs");
        if (!File.Exists(node) || !File.Exists(script))
            throw new EditError("Extract the complete Text Shortcuts ZIP before launching the app.");
        var info = new ProcessStartInfo(node, Quote(script) + " " + Quote(ApplicationPath) + " " + Quote(dataDirectory));
        info.WorkingDirectory = directory;
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.RedirectStandardInput = true;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        info.StandardOutputEncoding = utf8;
        foreach (var name in new[] { "NODE_OPTIONS", "NODE_PATH", "NODE_DEBUG", "NODE_TLS_REJECT_UNAUTHORIZED", "OPENAI_CUSTOM_HEADERS", "OPENAI_LOG" })
            info.EnvironmentVariables.Remove(name);
        var process = new Process { StartInfo = info, EnableRaisingEvents = true };
        process.OutputDataReceived += (sender, args) => { if (args.Data != null) Receive(process, args.Data); };
        process.ErrorDataReceived += (sender, args) => { }; // No text or token logs.
        process.Exited += (sender, args) => LostWorker(process);
        try
        {
            if (!process.Start()) throw new IOException("Could not start account service.");
            worker = process;
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }
        catch
        {
            process.Dispose();
            worker = null;
            throw new EditError("Could not start the ChatGPT account service.");
        }
    }

    internal async Task<Dictionary<string, object>> SendAsync(string action, string mode = null, string text = null,
        CancellationToken cancellation = default(CancellationToken))
    {
        if (warmup != null && !warmup.IsCompleted)
        {
            await Task.WhenAny(warmup, Task.Delay(Timeout.Infinite, cancellation));
            cancellation.ThrowIfCancellationRequested();
            await warmup;
        }
        return await SendCoreAsync(action, mode, text, cancellation);
    }

    private async Task<Dictionary<string, object>> SendCoreAsync(string action, string mode, string text,
        CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        Task<Dictionary<string, object>> task;
        Process process;
        int id;
        lock (sync)
        {
            if (pending != null) throw new EditError("Wait for the current ChatGPT operation to finish.");
            if (worker == null) Start();
            process = worker;
            pending = new TaskCompletionSource<Dictionary<string, object>>(TaskCreationOptions.RunContinuationsAsynchronously);
            task = pending.Task;
            id = ++requestId;
            WriteRequest(process, new { id = id, action = action, mode = mode, text = text });
        }

        var timeout = action == "connect" ? 205000 : 45000;
        var finished = await Task.WhenAny(task, Task.Delay(timeout), Task.Delay(Timeout.Infinite, cancellation));
        if (cancellation.IsCancellationRequested)
        {
            lock (sync)
            {
                if (worker == process && pending != null && pending.Task == task)
                    WriteRequest(process, new { id = id, action = "cancel" });
            }
            // Give the worker time to abort and release the active slot. An
            // unresponsive worker can be recreated for the next shortcut.
            if (await Task.WhenAny(task, Task.Delay(1500)) != task) CloseWorker(process);
            try { await task; }
            catch (EditError) { }
            cancellation.ThrowIfCancellationRequested();
        }
        if (finished != task)
        {
            CloseWorker(process);
            throw new EditError("The ChatGPT operation timed out. Try again.");
        }
        var reply = await task;
        var error = Field(reply, "error");
        if (error.Length != 0) throw new EditError(error);
        return reply;
    }

    private void WriteRequest(Process process, object request)
    {
        var json = new JavaScriptSerializer().Serialize(request);
        var bytes = utf8.GetBytes(json + "\n");
        try
        {
            var pipe = process.StandardInput.BaseStream;
            pipe.Write(bytes, 0, bytes.Length);
            pipe.Flush();
        }
        catch (IOException) { LostWorker(process); }
    }

    private void Receive(Process process, string line)
    {
        Dictionary<string, object> message;
        try { message = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(line); }
        catch (ArgumentException) { return; }
        catch (InvalidOperationException) { return; }
        if (message == null) return;
        lock (sync)
        {
            if (process != worker) return;
            Uri browser;
            if (Uri.TryCreate(Field(message, "browser"), UriKind.Absolute, out browser) &&
                (browser.GetLeftPart(UriPartial.Authority) == "https://auth.openai.com" ||
                 browser.AbsoluteUri == "https://chatgpt.com/settings/usage"))
            {
                try { Process.Start(new ProcessStartInfo(browser.AbsoluteUri) { UseShellExecute = true }); }
                catch (System.ComponentModel.Win32Exception)
                {
                    CloseWorker(process);
                }
                return;
            }
            object id;
            if (pending != null && message.TryGetValue("id", out id) && id is int && (int)id == requestId)
            {
                pending.TrySetResult(message);
                pending = null;
            }
        }
    }

    private void LostWorker(Process process)
    {
        lock (sync)
        {
            if (worker != process) return;
            worker = null;
            if (pending != null) pending.TrySetException(new EditError("The ChatGPT account service stopped. Try again."));
            pending = null;
            process.Dispose();
        }
    }

    private void CloseWorker(Process process)
    {
        lock (sync)
        {
            if (worker == null || worker != process) return;
            try { process.Kill(); }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            LostWorker(process);
        }
    }

    public void Dispose() { CloseWorker(worker); }

    internal static string Field(Dictionary<string, object> message, string field)
    {
        object value;
        return message.TryGetValue(field, out value) ? value as string ?? String.Empty : String.Empty;
    }

    internal static readonly string ApplicationPath = System.Windows.Forms.Application.ExecutablePath;
    internal static string Quote(string value) { return "\"" + value + "\""; }

    [DllImport("kernel32.dll")] private static extern IntPtr GetStdHandle(int handle);

    internal static int CredentialCommand(string command)
    {
        try
        {
            var encoding = new UTF8Encoding(false);
            using (var input = new StreamReader(new FileStream(new SafeFileHandle(GetStdHandle(-10), false), FileAccess.Read), encoding))
            using (var output = new StreamWriter(new FileStream(new SafeFileHandle(GetStdHandle(-11), false), FileAccess.Write), encoding))
            {
                var value = input.ReadToEnd();
                if (command == "--protect")
                    output.Write(Convert.ToBase64String(ProtectedData.Protect(encoding.GetBytes(value), null, DataProtectionScope.CurrentUser)));
                else
                    output.Write(encoding.GetString(ProtectedData.Unprotect(Convert.FromBase64String(value), null, DataProtectionScope.CurrentUser)));
            }
            return 0;
        }
        catch { return 1; }
    }
}
