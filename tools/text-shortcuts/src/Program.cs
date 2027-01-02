using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 1 && (args[0] == "--protect" || args[0] == "--unprotect"))
            return Auth.CredentialCommand(args[0]);
        if (args.Length == 1 && args[0] == "--stop") return Recovery.RequestStop();
        if (args.Length == 0) return Recovery.RunSupervisor(Application.ExecutablePath);
        if (args.Length != 1 || args[0] != "--tray") return 2;
        bool first;
        using (var single = new Mutex(true, "Local\\WindowsTextShortcuts", out first))
        {
            if (!first) return 10;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Text Shortcuts");
            Directory.CreateDirectory(data);
            using (var recovery = new Recovery.Session())
            using (var app = new TrayApp(data, recovery)) Application.Run(app);
        }
        return 0;
    }
}

internal sealed class TrayApp : ApplicationContext
{
    private sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        internal Action<int> Shortcut;
        internal HotkeyWindow() { CreateHandle(new CreateParams { Caption = "Text Shortcuts" }); }
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0312 && Shortcut != null) Shortcut(message.WParam.ToInt32());
            base.WndProc(ref message);
        }
        public void Dispose() { DestroyHandle(); }
    }

    private static readonly string[] Modes = { "grammar", "rewrite", "translate" };
    private static readonly string[] ModeNames = { "Fix grammar", "Rewrite prompt", "Translate to English" };
    private static readonly uint[] Keys = { 'G', 'P', 'T' };
    private readonly bool[] registered = new bool[3];
    private readonly string[] chords = new string[3];
    private readonly Auth auth;
    private readonly Recovery.Session recovery;
    private readonly HotkeyWindow window = new HotkeyWindow();
    private readonly NotifyIcon tray;
    private readonly ToolStripMenuItem viewResult;
    private readonly EditStatus editStatus = new EditStatus();
    private Native.ShortcutKeys shortcutKeys;
    private Settings settings;
    private ManualEditResult lastResult;
    private Form resultWindow;
    private bool working, accountBusy, exitRequested;
    private string lastError = "";
    private DateTime lastNotice;

    internal TrayApp(string directory, Recovery.Session recovery)
    {
        // Native hotkey messages need the same STA synchronization context as Settings.
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        this.recovery = recovery;
        auth = new Auth(directory);
        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings", null, (sender, args) => ShowSettings());
        viewResult = new ToolStripMenuItem("View last result") { Visible = false };
        viewResult.Click += (sender, args) => ShowManualResult();
        menu.Items.Add(viewResult);
        menu.Items.Add("Exit", null, (sender, args) => RequestExit());
        tray = new NotifyIcon { Text = "Text Shortcuts", Icon = SystemIcons.Application, ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += (sender, args) => ShowSettings();
        tray.BalloonTipClicked += (sender, args) => ShowSettings();
        window.Shortcut = Invoke;
        RegisterKeys();
        recovery.Start(RequestExit);
        try { Startup.Migrate(); }
        catch (Exception) { Notify("Could not update Windows startup settings."); }
        auth.Prewarm();
        var firstRun = Path.Combine(directory, "onboarded");
        if (!File.Exists(firstRun))
        {
            SynchronizationContext.Current.Post(_ =>
            {
                try { File.WriteAllText(firstRun, "1"); }
                catch (IOException) { }
                ShowSettings();
            }, null);
        }
    }

    private void RegisterKeys()
    {
        // A normal registration cannot claim Windows' reserved shell chords.
        // Capture only our exact chords before the shell handles their letters.
        if (shortcutKeys != null) shortcutKeys.Dispose();
        shortcutKeys = null;
        try { shortcutKeys = new Native.ShortcutKeys(Invoke); }
        catch (System.ComponentModel.Win32Exception) { }
        for (int i = 0; i < Keys.Length; i++)
        {
            chords[i] = "Win + Shift + " + (char)Keys[i];
            registered[i] = shortcutKeys != null;
        }
        var failed = chords.Where((chord, index) => !registered[index]).ToArray();
        if (failed.Length > 0) Notify("Unavailable shortcuts: " + String.Join(", ", failed) + ". See Settings.");
    }

    private async void Invoke(int id)
    {
        if (id < 1 || id > Modes.Length || working || exitRequested) return;
        var target = Native.Target.Current();
        if (accountBusy)
        {
            Notify("Wait for the current ChatGPT account operation.");
            return;
        }
        working = true;
        if (settings != null) settings.SetBusy(true);
        try
        {
            editStatus.Reset();
            var changed = await Replace.RunAsync(window.Handle, target, async (text, cancellation) =>
            {
                var response = await auth.SendAsync("transform", Modes[id - 1], text, cancellation);
                return Auth.Field(response, "text");
            }, (bounds, current) => editStatus.ShowProgress(target, bounds, current));
            if (changed) editStatus.Clear();
            else editStatus.ShowUnchanged();
        }
        catch (OperationCanceledException) { editStatus.ShowCancelled(); }
        catch (ManualEditResult result)
        {
            if (!exitRequested)
            {
                lastResult = result;
                viewResult.Visible = true;
                ShowEditFailure("Check your draft. View last result from the Text Shortcuts tray menu.");
            }
        }
        catch (EditError error) { ShowEditFailure(error.Message); }
        catch (Exception) { ShowEditFailure("Windows could not complete the edit safely."); }
        finally
        {
            working = false;
            if (settings != null) settings.SetBusy(accountBusy);
            if (exitRequested) ExitThread();
        }
    }

    private void ShowManualResult()
    {
        var result = lastResult;
        if (result == null || exitRequested) return;
        if (resultWindow != null) resultWindow.Close();
        var dialog = new Form
        {
            Text = "Text Shortcuts result", StartPosition = FormStartPosition.CenterScreen,
            ClientSize = new Size(560, 285), MinimumSize = new Size(380, 225)
        };
        var notice = new Label
        {
            Text = result.Message, Dock = DockStyle.Top, Height = 48,
            Padding = new Padding(8), UseMnemonic = false
        };
        var text = new TextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
            ScrollBars = ScrollBars.Vertical, Text = Native.WindowsLineEndings(result.Text), AccessibleName = "Edited text"
        };
        var close = new Button { Text = "Close", Dock = DockStyle.Bottom, Height = 32, DialogResult = DialogResult.Cancel };
        close.Click += (sender, args) => dialog.Close();
        dialog.CancelButton = close;
        dialog.Controls.Add(text);
        dialog.Controls.Add(notice);
        dialog.Controls.Add(close);
        dialog.Shown += (sender, args) => { text.Focus(); text.SelectAll(); };
        dialog.FormClosed += (sender, args) => { resultWindow = null; };
        resultWindow = dialog;
        dialog.Show();
    }

    private void ShowEditFailure(string message)
    {
        if (!editStatus.ShowFailure(message)) Notify(message);
    }

    private void Notify(string message)
    {
        if (message == lastError && DateTime.UtcNow - lastNotice < TimeSpan.FromSeconds(20)) return;
        lastError = message;
        lastNotice = DateTime.UtcNow;
        tray.ShowBalloonTip(4500, "Text Shortcuts", message, ToolTipIcon.Warning);
    }

    private void ShowSettings()
    {
        if (exitRequested) return;
        if (settings != null) { settings.Activate(); return; }
        settings = new Settings();
        settings.FormClosed += (sender, args) => { settings = null; };
        settings.SetKeys(chords, ModeNames, registered);
        try { settings.SetAutostart(Startup.IsEnabled()); }
        catch (Exception) { settings.ShowError("Could not read Windows startup settings."); }
        settings.AccountAction += Account;
        settings.ChangeAutostart += (enabled) =>
        {
            try
            {
                Startup.SetEnabled(enabled);
            }
            catch (Exception)
            {
                settings.SetAutostart(!enabled);
                settings.ShowError("Could not update Windows startup settings.");
            }
        };
        settings.Show();
        settings.SetBusy(working || accountBusy);
        if (!working && !accountBusy) Account("status");
    }

    private async void Account(string action)
    {
        if (working || accountBusy || exitRequested) return;
        accountBusy = true;
        if (settings != null) settings.SetBusy(true);
        try
        {
            var result = await auth.SendAsync(action);
            if (settings != null && action != "usage") settings.SetAccount(result);
        }
        catch (EditError error) { if (settings != null) settings.ShowError(error.Message); else Notify(error.Message); }
        catch (Exception) { if (settings != null) settings.ShowError("Could not check the ChatGPT connection."); }
        finally
        {
            accountBusy = false;
            if (settings != null) settings.SetBusy(working);
        }
    }

    private void RequestExit()
    {
        recovery.Stop();
        exitRequested = true;
        if (!working) ExitThread();
    }

    protected override void ExitThreadCore()
    {
        if (shortcutKeys != null) shortcutKeys.Dispose();
        auth.Dispose();
        editStatus.Dispose();
        if (resultWindow != null) resultWindow.Close();
        if (settings != null) settings.Close();
        tray.Visible = false;
        tray.ContextMenuStrip.Dispose();
        tray.Dispose();
        window.Dispose();
        base.ExitThreadCore();
    }
}
