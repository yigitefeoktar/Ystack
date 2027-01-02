using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

internal static class AuthWarmSmoke
{
    private static int Main(string[] args)
    {
        if (args.Length == 3 && args[0].EndsWith("worker.mjs", StringComparison.Ordinal)) return Worker();
        if (args.Length == 1 && args[0] == "--test")
        {
            try { TestAsync().GetAwaiter().GetResult(); return 0; }
            catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        }
        var tempRoot = Path.GetFullPath(Path.GetTempPath());
        var fixture = Path.Combine(tempRoot, "text-shortcuts-warm-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Combine(fixture, "auth"));
            var self = Assembly.GetExecutingAssembly().Location;
            File.Copy(self, Path.Combine(fixture, "node.exe"));
            var test = Path.Combine(fixture, "AuthWarmSmoke.exe");
            File.Copy(self, test);
            File.WriteAllText(Path.Combine(fixture, "auth", "worker.mjs"), "synthetic");
            using (var runner = Process.Start(new ProcessStartInfo(test, "--test")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true }))
            {
                var output = runner.StandardOutput.ReadToEnd();
                var errors = runner.StandardError.ReadToEnd();
                runner.WaitForExit();
                Console.Write(output); Console.Error.Write(errors);
                return runner.ExitCode;
            }
        }
        finally
        {
            if (Path.GetDirectoryName(Path.GetFullPath(fixture)).TrimEnd(Path.DirectorySeparatorChar) == tempRoot.TrimEnd(Path.DirectorySeparatorChar) &&
                Path.GetFileName(fixture).StartsWith("text-shortcuts-warm-", StringComparison.Ordinal))
                Directory.Delete(fixture, true);
        }
    }

    private static int Worker()
    {
        var serializer = new JavaScriptSerializer();
        var warmed = false;
        string line;
        while ((line = Console.ReadLine()) != null)
        {
            var request = serializer.Deserialize<Dictionary<string, object>>(line);
            if ((string)request["action"] == "warmup") { Thread.Sleep(400); warmed = true; }
            Console.WriteLine(serializer.Serialize(new { id = request["id"], text = "Warm service accepted the edit.", warmed = warmed }));
        }
        return 0;
    }

    private static async Task TestAsync()
    {
        using (var auth = new Auth("synthetic profile"))
        using (var cancel = new CancellationTokenSource(50))
        {
            auth.Prewarm();
            var cancelled = false;
            try { await auth.SendAsync("transform", "grammar", "synthetic input", cancel.Token); }
            catch (OperationCanceledException) { cancelled = true; }
            if (!cancelled) throw new Exception("Cancelling a shortcut during warmup failed.");
            var reply = await auth.SendAsync("transform", "grammar", "synthetic input");
            if (Auth.Field(reply, "text") != "Warm service accepted the edit." || !Equals(reply["warmed"], true))
                throw new Exception("The first edit failed to wait for connection warmup.");
            Console.WriteLine("First edit waited for warmup; cancellation during warmup left the worker usable.");
        }
    }
}
