using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

// Run on an idle, interactive Windows desktop. External fixtures should contain
// only the synthetic text "before bad grammar after" in a focused editor.
internal static class WindowsSmoke
{
    private delegate bool EnumWindowCallback(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowCallback callback, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr h, StringBuilder text, int count);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr h, int command);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr process);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint from, uint to, bool attach);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();

    private sealed class ClipboardWindow : NativeWindow
    {
        internal ClipboardWindow() { CreateHandle(new CreateParams { Caption = "Test clipboard owner" }); }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var exit = 1;
        var sink = new ClipboardWindow();
        var timer = new Timer { Interval = 100 };
        using (var fixture = new Form { Text = "Text Shortcuts WinForms fixture", ClientSize = new Size(350, 160) })
        {
            var editor = new RichTextBox { Dock = DockStyle.Fill, Text = "before bad grammar after" };
            fixture.Controls.Add(editor);
            timer.Tick += async (sender, eventArgs) =>
            {
                timer.Stop();
                try
                {
                    if (args.Length == 1 && args[0] == "--status-fixture")
                    {
                        fixture.Show();
                        editor.Focus();
                        await Task.Delay(100);
                        await RunStatus(editor);
                    }
                    else if (args.Length == 0 || args[0] == "--native-fixture")
                    {
                        if (args.Length == 0)
                        {
                            fixture.Show();
                            editor.Focus();
                            await Task.Delay(200);
                            await Run(sink.Handle, fixture.Handle, true);
                        }
                        else
                        {
                            var target = new Native.Target { Focus = editor.Handle };
                            editor.Select(7, 11);
                            if (!Native.SupportsNativeReplace(target))
                                throw new Exception("Native RichEdit fixture not recognized. Focus class: " + Native.ClassName(target));
                            Native.ReplaceSelectionInControl(target.Focus, "good wording");
                            if (editor.Text != "before good wording after" || !editor.CanUndo)
                                throw new Exception("Native replacement or undo support failed.");
                            editor.Undo();
                            if (editor.Text != "before bad grammar after")
                                throw new Exception("Native undo did not restore the fixture.");
                            VerifyLeadingWhitespace(editor);
                            Console.WriteLine("Direct RichEdit replacement, leading whitespace, and undo passed.");
                        }
                    }
                    else
                    {
                        var target = Find(args[0]);
                        await Run(sink.Handle, target, false);
                    }
                    exit = 0;
                }
                catch (Exception error) { Console.Error.WriteLine(error); }
                finally { Application.ExitThread(); }
            };
            timer.Start();
            Application.Run();
        }
        return exit;
    }

    private static void VerifyLeadingWhitespace(RichTextBox editor)
    {
        const string prefix = "  \t\n\u00a0 ";
        const string original = prefix + "This are a test.";
        const string edited = "This is a test.";
        const string expected = prefix + edited;
        if (Replace.PreserveLeadingWhitespace(original, edited) != expected ||
            Replace.PreserveLeadingWhitespace(original, "\t " + edited) != expected ||
            Replace.PreserveLeadingWhitespace(original, expected) != expected ||
            Replace.PreserveLeadingWhitespace(original, original.TrimStart()) != original ||
            Replace.PreserveLeadingWhitespace(original.TrimStart(), edited) != edited)
            throw new Exception("The edit did not preserve the original leading whitespace exactly.");

        editor.Text = original;
        editor.SelectAll();
        Native.ReplaceSelectionInControl(editor.Handle, Replace.PreserveLeadingWhitespace(editor.SelectedText, edited));
        if (editor.Text != expected || !editor.CanUndo)
            throw new Exception("The native editor lost the leading whitespace.");
        editor.Undo();
        if (editor.Text != original)
            throw new Exception("Undo did not restore the original whitespace and sentence.");
    }

    private static async Task RunStatus(RichTextBox editor)
    {
        var foreground = GetForegroundWindow();
        if (foreground == IntPtr.Zero) throw new Exception("The test requires an interactive desktop.");
        var target = Native.Target.Current();
        editor.Select(7, 11);
        var before = editor.Text;
        var selection = await Selection.ReadForEditAsync(target, () => target.Equals(Native.Target.Current()));
        using (var status = new EditStatus())
        {
            status.ShowProgress(target, selection.FieldBounds, () => target.Equals(Native.Target.Current()));
            await Task.Delay(150);
            const int expectedStyles = 0x080800a0; // no activate, layered, tool window, click through
            var styles = GetWindowLong(status.Handle, -20);
            var field = Native.InlineBounds(target, selection.FieldBounds);
            if (!status.IsShowing || !status.AccessibleName.Contains("Getting your text ready") ||
                (styles & expectedStyles) != expectedStyles ||
                GetForegroundWindow() != foreground ||
                !field.Contains(status.Bounds))
                throw new Exception(String.Format("Progress check failed. Visible={0}, styles=0x{1:x8}, foreground before={2}, after={3}, popup={4}, editor window={5}, bounds={6}, UIA field={7}, converted field={8}.",
                    status.IsShowing, styles, foreground, GetForegroundWindow(), status.Handle, editor.FindForm().Handle, status.Bounds, selection.FieldBounds, field));

            status.ShowFailure("The selection changed.");
            if (!status.IsShowing || !status.AccessibleName.Contains("The selection changed."))
                throw new Exception("The failure did not replace the progress message.");
            status.ShowProgress(target, selection.FieldBounds, () => target.Equals(Native.Target.Current()));
            status.ShowUnchanged();
            if (!status.IsShowing || status.AccessibleName != "No changes needed.")
                throw new Exception("The no-change message did not replace the failure.");
            await Task.Delay(2600);
            if (status.IsShowing) throw new Exception("The result popup did not dismiss itself.");
            var selectionStillCurrent = true;
            status.ShowProgress(target, selection.FieldBounds, () => selectionStillCurrent);
            selectionStillCurrent = false;
            await Task.Delay(200);
            if (status.IsShowing) throw new Exception("Inline progress stayed visible after the selection changed.");
            status.ShowCancelled();
            if (!status.IsShowing || status.AccessibleName != "Edit cancelled.")
                throw new Exception("Cancellation did not replace the progress message.");
            status.ShowProgress(target, selection.FieldBounds, () => target.Equals(Native.Target.Current()));
            status.Clear();
            if (status.IsShowing || GetForegroundWindow() != foreground ||
                editor.Text != before || editor.SelectionStart != 7 || editor.SelectionLength != 11)
                throw new Exception("Showing or clearing status changed the editor or its selection.");
        }
        Console.WriteLine("Progress, failure and no-change feedback passed. Focus and selection were preserved.");
    }

    private static async Task Run(IntPtr owner, IntPtr window, bool local)
    {
        if (window == IntPtr.Zero) throw new Exception("Could not find the test window.");
        var foreground = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
        var thread = GetCurrentThreadId();
        if (foreground != 0 && foreground != thread) AttachThreadInput(thread, foreground, true);
        ShowWindow(window, 5);
        SetForegroundWindow(window);
        if (foreground != 0 && foreground != thread) AttachThreadInput(thread, foreground, false);
        await Task.Delay(300);
        if (GetForegroundWindow() != window) throw new Exception("Could not focus the test window.");
        var editor = local ? (RichTextBox)Control.FromHandle(window).Controls[0] : null;

        SelectAll(editor);
        await Task.Delay(250);
        var target = Native.Target.Current();
        var selected = await Selection.ReadAsync(target, true);
        if (selected.Text.TrimEnd() != "before bad grammar after")
            throw new Exception("Wrong text selected in the synthetic fixture.");
        var observedClipboard = Clipboard.GetText();
        var beforeFormats = Clipboard.GetDataObject();
        var names = beforeFormats == null ? new string[0] : beforeFormats.GetFormats(false);
        await Replace.RunAsync(owner, target, async (input, cancellation) => { await Task.Delay(100, cancellation); return "After a safe replacement."; });
        SelectAll(editor);
        await Task.Delay(120);
        var result = await Selection.ReadAsync(target, true);
        if (result.Text.TrimEnd() != "After a safe replacement.") throw new Exception("Paste did not replace the synthetic selection.");
        if (Clipboard.GetText() != observedClipboard) throw new Exception("Clipboard text changed after the edit.");
        var afterFormats = Clipboard.GetDataObject();
        if (names.Any(name => afterFormats == null || !afterFormats.GetDataPresent(name, false)))
            throw new Exception("A clipboard format was lost.");
        if (editor != null) editor.Undo();
        else SendKeys.SendWait("^z");
        await Task.Delay(180);
        SelectAll(editor);
        await Task.Delay(120);
        selected = await Selection.ReadAsync(target, true);
        if (selected.Text.TrimEnd() != "before bad grammar after") throw new Exception("Undo did not restore the fixture text.");
        Console.WriteLine("Selection, automatic replacement, clipboard restore and undo passed.");

        if (!local) return;
        // Move the caret during the simulated network request. The edit must abort.
        var moved = false;
        try
        {
            await Replace.RunAsync(owner, target, async (input, cancellation) =>
            {
                SendKeys.SendWait("{RIGHT}");
                await Task.Delay(120);
                return "This must never be pasted.";
            });
        }
        catch (EditError) { moved = true; }
        if (!moved) throw new Exception("Changing the selection did not cancel the edit.");
        SelectAll(editor);
        await Task.Delay(120);
        selected = await Selection.ReadAsync(target, true);
        if (selected.Text.TrimEnd() != "before bad grammar after") throw new Exception("The cancelled edit changed the fixture.");
        Console.WriteLine("Caret movement during the request cancelled replacement.");

        var cancelled = false;
        var signalled = false;
        try
        {
            await Replace.RunAsync(owner, target, async (input, cancellation) =>
            {
                SendKeys.SendWait("{ESC}");
                await Task.Delay(120);
                signalled = cancellation.IsCancellationRequested;
                return "This late result must never be pasted.";
            });
        }
        catch (OperationCanceledException) { cancelled = true; }
        if (!cancelled || !signalled || editor.Text != "before bad grammar after" || Clipboard.GetText() != observedClipboard)
            throw new Exception("Esc failed to cancel the edit or changed the draft or clipboard.");
        Console.WriteLine("Esc cancelled the request and ignored a late reply.");
        await VerifyAutomaticSelection(owner, target, editor);
    }

    private static void SelectAll(RichTextBox editor)
    {
        if (editor != null) editor.SelectAll();
        else SendKeys.SendWait("^a");
    }

    private static async Task VerifyAutomaticSelection(IntPtr owner, Native.Target target, RichTextBox editor)
    {
        if (!Selection.ReplacementTextMatches("old\r\n", "new\n", "new\r\n") ||
            Selection.ReplacementTextMatches("draft\n", "draft", "draft\n") ||
            Selection.ReplacementTextMatches("old", "new", "newold"))
            throw new Exception("Paste acknowledgement accepted unchanged or prepended text, or rejected equivalent line endings.");
        if (!Selection.CoversWholeField("one\ntwo\n", "one\r\ntwo", "", "\r\n") ||
            Selection.CoversWholeField("one\ntwo", "one", "", "\ntwo") ||
            Selection.CoversWholeField("one\ntwo", "one\ntwo", "unselected prefix", ""))
            throw new Exception("Whole-field verification mishandled a terminal line break or accepted a partial selection.");
        const string original = "before bad grammar after";
        editor.Select(3, 0);
        var changed = await Replace.RunAsync(owner, target, (input, cancellation) =>
        {
            if (input.TrimEnd('\r', '\n') != original || editor.SelectedText != original)
                throw new Exception("The edit did not automatically select the focused field.");
            return Task.FromResult("rewritten whole field");
        });
        if (!changed || editor.Text != "rewritten whole field")
            throw new Exception("The automatically selected field was not replaced.");
        editor.Undo();
        if (editor.Text != original) throw new Exception("Undo did not restore the automatically selected text.");

        editor.Select(7, 11);
        await Replace.RunAsync(owner, target, (input, cancellation) =>
        {
            if (input != "bad grammar") throw new Exception("A manual selection expanded to the whole field.");
            return Task.FromResult("good wording");
        });
        if (editor.Text != "before good wording after") throw new Exception("The edit replaced text outside the manual selection.");

        const string indented = "  \tThis are a test.";
        editor.Text = indented;
        editor.Select(0, 0);
        changed = await Replace.RunAsync(owner, target, (input, cancellation) =>
        {
            if (input.TrimEnd('\r', '\n') != indented)
                throw new Exception("Automatic selection lost the original indentation.");
            return Task.FromResult("This is a test.");
        });
        if (!changed || editor.Text != "  \tThis is a test." || !editor.CanUndo)
            throw new Exception("The full edit did not keep the original indentation.");
        editor.Undo();
        if (editor.Text != indented) throw new Exception("Undo did not restore the indented field.");

        editor.Text = new string('x', 16001);
        editor.Select(3, 0);
        var rejected = false;
        try
        {
            await Replace.RunAsync(owner, target, (input, cancellation) => { throw new Exception("An oversized field reached the transform."); });
        }
        catch (EditError) { rejected = true; }
        if (!rejected || editor.SelectionStart != 3 || editor.SelectionLength != 0)
            throw new Exception("An oversized field was not rejected before selecting.");
        Console.WriteLine("Whole-field selection, manual selection, undo, and the length limit passed.");
    }

    private static IntPtr Find(string contains)
    {
        var result = IntPtr.Zero;
        EnumWindows((window, data) =>
        {
            if (!IsWindowVisible(window)) return true;
            var title = new StringBuilder(250);
            GetWindowText(window, title, title.Capacity);
            if (!title.ToString().Contains(contains)) return true;
            result = window;
            return false;
        }, IntPtr.Zero);
        return result;
    }
}
