using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

internal sealed class Settings : Form
{
    internal event Action<string> AccountAction;
    internal event Action<bool> ChangeAutostart;
    private readonly Label account = new Label(), model = new Label(), error = new Label();
    private readonly Button connect = new Button(), disconnect = new Button(), usage = new Button();
    private readonly CheckBox autostart = new CheckBox();
    private readonly Label[] keys = { new Label(), new Label(), new Label() };
    private bool initializing, connected;

    internal Settings()
    {
        Text = "Text Shortcuts";
        Font = new Font("Segoe UI", 10f);
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(520, 414);
        MinimumSize = new Size(525, 450);
        MaximizeBox = false;
        Icon = SystemIcons.Application;
        BackColor = SystemColors.Window;

        Add(new Label { Text = "Text Shortcuts", Font = new Font("Segoe UI Semibold", 20f) }, 22, 16, 460, 42);
        Add(new Label { Text = "Click in a text field or highlight a passage, then press a shortcut." }, 24, 62, 470, 23);
        var group = new GroupBox { Text = "ChatGPT account" };
        Add(group, 22, 98, 475, 139);
        Place(group, account, 14, 24, 445, 22);
        account.Text = "Checking connection…";
        Place(group, model, 14, 50, 445, 22);
        connect.Text = "Continue with ChatGPT";
        disconnect.Text = "Disconnect";
        usage.Text = "Manage usage";
        Place(group, connect, 14, 85, 177, 33);
        Place(group, disconnect, 199, 85, 104, 33);
        Place(group, usage, 311, 85, 135, 33);
        connect.Click += (sender, args) => InvokeAccount("connect");
        disconnect.Click += (sender, args) => InvokeAccount("disconnect");
        usage.Click += (sender, args) => InvokeAccount("usage");

        for (var index = 0; index < keys.Length; index++)
            Add(keys[index], 24, 246 + index * 24, 470, 23);
        Add(new Label { Text = "These shortcuts run only Text Shortcuts while it is open." }, 24, 322, 470, 23);
        autostart.Text = "Start automatically with Windows";
        autostart.CheckedChanged += (sender, args) => { if (!initializing && ChangeAutostart != null) ChangeAutostart(autostart.Checked); };
        Add(autostart, 24, 350, 470, 23);
        error.ForeColor = SystemColors.HotTrack;
        Add(error, 24, 380, 470, 30);
    }

    private void Add(Control control, int x, int y, int width, int height)
    {
        Place(this, control, x, y, width, height);
    }

    private static void Place(Control parent, Control control, int x, int y, int width, int height)
    {
        control.SetBounds(x, y, width, height);
        parent.Controls.Add(control);
    }

    private void InvokeAccount(string action)
    {
        error.Text = "";
        if (action == "connect") account.Text = "Finish connecting in your browser…";
        if (AccountAction != null) AccountAction(action);
    }

    internal void SetBusy(bool busy)
    {
        connect.Enabled = usage.Enabled = !busy;
        disconnect.Enabled = !busy && connected;
    }

    internal void SetKeys(string[] chords, string[] names, bool[] registered)
    {
        for (var index = 0; index < keys.Length; index++)
            keys[index].Text = chords[index] + "   ·   " + names[index] + (registered[index] ? "" : "  (unavailable)");
    }

    internal void SetAutostart(bool enabled)
    {
        initializing = true;
        autostart.Checked = enabled;
        initializing = false;
    }

    internal void SetAccount(Dictionary<string, object> state)
    {
        var status = Auth.Field(state, "status");
        connected = status == "connected" || status == "reauth_required";
        object sharing;
        if (state.TryGetValue("sharing", out sharing) && Equals(sharing, true))
        {
            var email = Auth.Field(state, "email");
            account.Text = String.IsNullOrEmpty(email) ? "Using ChatGPT plan" : "Using ChatGPT plan · " + email;
        }
        else if (status == "reauth_required") account.Text = "Reconnect your ChatGPT account";
        else if (connected) account.Text = "Connected · ChatGPT plan usage needs permission";
        else account.Text = "ChatGPT account disconnected";
        model.Text = Auth.Field(state, "model");
        connect.Text = connected ? "Reconnect ChatGPT" : "Continue with ChatGPT";
    }

    internal void ShowError(string message)
    {
        if (account.Text.StartsWith("Finish connecting") || account.Text.StartsWith("Checking"))
            account.Text = "ChatGPT connection needs attention";
        error.Text = message;
    }
}
