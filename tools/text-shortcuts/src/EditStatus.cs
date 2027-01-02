using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class EditStatus : Form
{
    private readonly Timer monitor = new Timer { Interval = 100 };
    private string message = "";
    private Rectangle messageBounds;
    private Rectangle field;
    private Native.Target target;
    private Func<bool> stillEditing;
    private DateTime expires;
    private TextFormatFlags textFlags;

    internal EditStatus()
    {
        Text = "Text Shortcuts status";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Opacity = 0.97;
        AutoScaleMode = AutoScaleMode.None;
        Font = SystemFonts.MessageBoxFont;
        monitor.Tick += (sender, args) =>
        {
            if (DateTime.UtcNow >= expires || !target.Equals(Native.Target.Current()) ||
                (stillEditing != null && !stillEditing())) Clear();
        };
    }

    internal bool IsShowing { get { return IsHandleCreated && IsWindowVisible(Handle); } }

    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after,
        int x, int y, int width, int height, uint flags);

    protected override CreateParams CreateParams
    {
        get
        {
            var style = base.CreateParams;
            // The layered form passes pointer input to the editor beneath it.
            // The popup leaves focus on the editor and stays out of Alt+Tab.
            style.ExStyle |= 0x00000020 | 0x00000080 | 0x08000000;
            return style;
        }
    }

    internal void ShowProgress(Native.Target editor, Rectangle fieldBounds, Func<bool> current)
    {
        Clear();
        if (!current() || fieldBounds.IsEmpty) return;
        target = editor;
        field = Native.InlineBounds(editor, fieldBounds);
        stillEditing = current;
        if (!Display("Getting your text ready…  Esc to cancel", false, 0)) Clear();
    }

    internal bool ShowFailure(string detail)
    {
        var displayed = CanShowResult() && Display(detail, true, 7500);
        if (!displayed) Clear();
        return displayed;
    }

    internal void ShowUnchanged()
    {
        if (!CanShowResult() || !Display("No changes needed.", false, 2400)) Clear();
    }

    internal void ShowCancelled()
    {
        if (!target.Equals(Native.Target.Current()) || !Display("Edit cancelled.", false, 1800)) Clear();
    }

    internal void Reset()
    {
        Clear();
        field = Rectangle.Empty;
    }

    private bool CanShowResult()
    {
        return IsShowing && target.Equals(Native.Target.Current()) && stillEditing != null && stillEditing();
    }

    private bool Display(string text, bool error, int duration)
    {
        var visibleField = Rectangle.Intersect(field, Screen.FromRectangle(field).WorkingArea);
        const int padding = 5;
        var maxWidth = Math.Min(320, visibleField.Width - 2 * padding);
        if (maxWidth < 32 || visibleField.Height < 12) return false;
        textFlags = TextFormatFlags.NoPrefix | (error ? TextFormatFlags.WordBreak :
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        var layout = TextRenderer.MeasureText(text, Font, new Size(maxWidth, int.MaxValue), textFlags);
        if (layout.Height > visibleField.Height || (error && layout.Width > maxWidth)) return false;
        var width = Math.Min(maxWidth, layout.Width) + 2 * padding;
        var height = Math.Min(visibleField.Height, layout.Height + 4);
        messageBounds = new Rectangle(padding, (height - layout.Height) / 2, width - 2 * padding, layout.Height);
        var highContrast = SystemInformation.HighContrast;
        BackColor = highContrast ? SystemColors.Info : error ? Color.FromArgb(104, 37, 46) : Color.FromArgb(32, 44, 60);
        ForeColor = highContrast ? SystemColors.InfoText : Color.White;
        message = text;
        AccessibleName = text;

        const uint showWithoutActivation = 0x0040 | 0x0010;
        if (!SetWindowPos(Handle, new IntPtr(-1), visibleField.Right - width, visibleField.Bottom - height,
            width, height, showWithoutActivation)) return false;
        Invalidate();
        expires = duration == 0 ? DateTime.MaxValue : DateTime.UtcNow.AddMilliseconds(duration);
        if (duration > 0) stillEditing = null;
        monitor.Start();
        return true;
    }

    internal void Clear()
    {
        monitor.Stop();
        stillEditing = null;
        if (IsHandleCreated) ShowWindow(Handle, 0);
    }

    protected override void OnPaint(PaintEventArgs args)
    {
        base.OnPaint(args);
        TextRenderer.DrawText(args.Graphics, message, Font, messageBounds, ForeColor, textFlags);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) monitor.Dispose();
        base.Dispose(disposing);
    }
}
