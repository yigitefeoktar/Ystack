using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

internal static partial class Native
{
    internal const uint ModAlt = 1, ModControl = 2, ModShift = 4, ModWin = 8, ModNoRepeat = 0x4000;
    internal static readonly UIntPtr InputTag = new UIntPtr(0x54585348);

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo
    {
        internal uint Size, Flags;
        internal IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        internal int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ScreenRect { internal int Left, Top, Right, Bottom; }

    internal struct Target : IEquatable<Target>
    {
        internal IntPtr Window, Focus;
        internal uint Process;

        internal static Target Current()
        {
            var window = GetForegroundWindow();
            uint process;
            var thread = GetWindowThreadProcessId(window, out process);
            var gui = new GuiThreadInfo { Size = (uint)Marshal.SizeOf(typeof(GuiThreadInfo)) };
            if (thread == 0 || !GetGUIThreadInfo(thread, ref gui) || gui.Focus == IntPtr.Zero ||
                gui.Active != window || (gui.Flags & 30) != 0)
                return new Target();
            return new Target { Window = window, Focus = gui.Focus, Process = process };
        }

        public bool Equals(Target other)
        {
            return Window != IntPtr.Zero && Window == other.Window && Focus == other.Focus && Process == other.Process;
        }

        internal bool OwnsEditorProcess(int process)
        {
            if (process == Process) return true;
            // A WebView can host its focused child window in a separate process.
            uint focusedProcess;
            return IsChild(Window, Focus) &&
                GetWindowThreadProcessId(Focus, out focusedProcess) != 0 && process == focusedProcess;
        }
    }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] private static extern bool IsChild(IntPtr parent, IntPtr window);
    [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out ScreenRect rect);
    [DllImport("user32.dll")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll", SetLastError = true)] internal static extern bool RegisterHotKey(IntPtr window, int id, uint mods, uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string module);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int id, Hook callback, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
    [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module, WinEvent callback, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, Input[] inputs, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int count);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, UIntPtr wParam, string lParam,
        uint flags, uint milliseconds, out UIntPtr result);

    private delegate IntPtr Hook(int code, IntPtr message, IntPtr data);
    private delegate void WinEvent(IntPtr hook, uint evt, IntPtr window, int objectId, int childId, uint thread, uint timestamp);

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyEvent { internal uint Key, Scan, Flags, Time; internal UIntPtr Tag; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input { internal uint Type; internal InputData Data; }
    [StructLayout(LayoutKind.Explicit)]
    private struct InputData
    {
        [FieldOffset(0)] internal KeyboardInput Key;
        [FieldOffset(0)] internal MouseInput Mouse;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput { internal ushort Key, Scan; internal uint Flags, Time; internal UIntPtr Tag; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput { internal int X, Y; internal uint Data, Flags, Time; internal UIntPtr Tag; }

    private static Input Key(ushort key, bool up)
    {
        return new Input { Type = 1, Data = new InputData { Key = new KeyboardInput { Key = key, Flags = up ? 2u : 0u, Tag = InputTag } } };
    }

    internal static bool ModifiersDown()
    {
        return GetAsyncKeyState(0x10) < 0 || GetAsyncKeyState(0x11) < 0 || GetAsyncKeyState(0x12) < 0 ||
            GetAsyncKeyState(0x5b) < 0 || GetAsyncKeyState(0x5c) < 0;
    }

    internal static Rectangle InlineBounds(Target target, Rectangle physical)
    {
        if (physical.Width <= 0 || physical.Height <= 0 || !target.Equals(Target.Current())) return Rectangle.Empty;
        ScreenRect logical, pixels;
        if (!GetWindowRect(target.Window, out logical)) return Rectangle.Empty;
        // UI Automation reports physical pixels. Measure the same foreground
        // window in both coordinate spaces so the inline text follows its DPI.
        var original = SetThreadDpiAwarenessContext(new IntPtr(-3)); // Per-monitor aware
        if (original == IntPtr.Zero) return Rectangle.Empty;
        try
        {
            if (!GetWindowRect(target.Window, out pixels) || pixels.Right <= pixels.Left || pixels.Bottom <= pixels.Top)
                return Rectangle.Empty;
        }
        finally { SetThreadDpiAwarenessContext(original); }
        var scaleX = (double)(logical.Right - logical.Left) / (pixels.Right - pixels.Left);
        var scaleY = (double)(logical.Bottom - logical.Top) / (pixels.Bottom - pixels.Top);
        var bounds = Rectangle.FromLTRB(
            logical.Left + (int)Math.Ceiling((physical.Left - pixels.Left) * scaleX),
            logical.Top + (int)Math.Ceiling((physical.Top - pixels.Top) * scaleY),
            logical.Left + (int)Math.Floor((physical.Right - pixels.Left) * scaleX),
            logical.Top + (int)Math.Floor((physical.Bottom - pixels.Top) * scaleY));
        return Rectangle.Intersect(bounds, Rectangle.FromLTRB(logical.Left, logical.Top, logical.Right, logical.Bottom));
    }

    internal static string ClassName(Target target)
    {
        var name = new StringBuilder(128);
        GetClassName(target.Focus, name, name.Capacity);
        return name.ToString();
    }

    internal static bool SupportsNativeReplace(Target target)
    {
        var className = ClassName(target).ToUpperInvariant();
        if (className.StartsWith("WINDOWSFORMS10.RICHEDIT50W.", StringComparison.Ordinal) ||
            className.StartsWith("WINDOWSFORMS10.RICHEDIT20W.", StringComparison.Ordinal)) return true;
        switch (className)
        {
            case "EDIT":
            case "RICHEDIT20W":
            case "RICHEDIT50W":
            case "RICHEDITD2DPT":
                return true;
            default:
                return false;
        }
    }

    internal static void ReplaceNative(Target target, string text)
    {
        if (!target.Equals(Target.Current()) || ModifiersDown()) throw Selection.Changed();
        ReplaceSelectionInControl(target.Focus, text);
    }

    internal static bool SupportsLiteralTyping(Target target, string text)
    {
        // A short printable line can be sent as Unicode packets. Enter, Tab,
        // and other control characters have editor-specific actions.
        var className = ClassName(target);
        if (text.Length > 1024 || (className != "Chrome_RenderWidgetHostHWND" && className != "Chrome_WidgetWin_1"))
            return false;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (Char.IsControl(character) || character == '\u2028' || character == '\u2029' || character == '\ufffc')
                return false;
            if (Char.IsSurrogate(character))
            {
                if (!Char.IsSurrogatePair(text, index)) return false;
                index++;
            }
        }
        return true;
    }

    internal static void ReplaceSelectionInControl(IntPtr editor, string text)
    {
        UIntPtr ignored;
        // EM_REPLACESEL targets the verified HWND and wParam=TRUE enables undo.
        // It is a system message, so Windows marshals the text between processes.
        if (SendMessageTimeout(editor, 0xc2, new UIntPtr(1), WindowsLineEndings(text), 0x22, 1000, out ignored) == IntPtr.Zero)
            throw new EditError("Windows could not confirm the editor accepted the replacement.");
    }

    internal static string WindowsLineEndings(string text)
    {
        return text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
    }

    // The hooks exist only during an edit. They remember whether any input
    // occurred, without collecting typed characters or logging events.
    internal sealed class InputGuard : IDisposable
    {
        private readonly Target target;
        private readonly Hook keyHook, mouseHook;
        private readonly WinEvent foregroundCallback;
        private readonly TaskCompletionSource<bool> escape = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        private IntPtr keyboard, mouse, foreground;
        private volatile bool cancelled;
        private bool acceptsEscape = true;
        private bool allowedPaste;
        private ClipboardLease clipboard;

        internal InputGuard(Target target)
        {
            this.target = target;
            keyHook = OnKey;
            mouseHook = OnMouse;
            foregroundCallback = OnForeground;
            var module = GetModuleHandle(null);
            keyboard = SetWindowsHookEx(13, keyHook, module, 0);
            mouse = SetWindowsHookEx(14, mouseHook, module, 0);
            foreground = SetWinEventHook(3, 3, IntPtr.Zero, foregroundCallback, 0, 0, 0);
            if (keyboard == IntPtr.Zero || mouse == IntPtr.Zero || foreground == IntPtr.Zero)
            {
                Dispose();
                throw new EditError("Windows could not monitor the selection safely.");
            }
        }

        internal bool Current { get { return !cancelled && target.Equals(Target.Current()); } }
        internal bool AllowedPaste { get { return allowedPaste; } }
        internal Task Escape { get { return escape.Task; } }

        internal void BeginReplacement()
        {
            if (!Current) throw Selection.Changed();
            acceptsEscape = false;
        }

        internal void SelectAll()
        {
            if (!Current || ModifiersDown()) throw Selection.Changed();
            // Use the editor's keyboard path so its internal selection state is
            // updated as well as the selection exposed through accessibility.
            var keys = new[] { Key(0x11, false), Key(0x41, false), Key(0x41, true), Key(0x11, true) };
            var sent = SendInput((uint)keys.Length, keys, Marshal.SizeOf(typeof(Input)));
            if (sent > 0 && sent < keys.Length)
                SendInput(2, new[] { Key(0x41, true), Key(0x11, true) }, Marshal.SizeOf(typeof(Input)));
            if (sent != keys.Length)
                throw new EditError("Windows blocked automatic selection. Highlight the text and try again.");
        }

        internal void Paste(ClipboardLease lease)
        {
            if (!Current || ModifiersDown() || !lease.IsCurrent)
                throw new EditError("The selection or clipboard changed. Select the text and try again.");
            clipboard = lease;
            var keys = new[] { Key(0x11, false), Key(0x56, false), Key(0x56, true), Key(0x11, true) };
            var sent = SendInput((uint)keys.Length, keys, Marshal.SizeOf(typeof(Input)));
            if (sent > 0 && sent < keys.Length)
                SendInput(2, new[] { Key(0x56, true), Key(0x11, true) }, Marshal.SizeOf(typeof(Input)));
            if (sent != keys.Length)
                throw new EditError("Windows blocked the paste. Use an editor running at the same privilege level.");
        }

        internal bool TypeLiteral(string text)
        {
            if (!Current || ModifiersDown()) throw Selection.Changed();
            var keys = new Input[text.Length * 2];
            for (var index = 0; index < text.Length; index++)
            {
                var key = new KeyboardInput { Scan = text[index], Flags = 4, Tag = InputTag };
                keys[index * 2] = new Input { Type = 1, Data = new InputData { Key = key } };
                key.Flags |= 2;
                keys[index * 2 + 1] = new Input { Type = 1, Data = new InputData { Key = key } };
            }
            return SendInput((uint)keys.Length, keys, Marshal.SizeOf(typeof(Input))) == keys.Length;
        }

        internal void SyncSelection()
        {
            if (!Current || ModifiersDown()) throw Selection.Changed();
            // A modifier release lets editors that sync on keyup observe the
            // accessibility selection without moving the caret or typing.
            var keys = new[] { Key(0x10, false), Key(0x10, true) };
            var sent = SendInput((uint)keys.Length, keys, Marshal.SizeOf(typeof(Input)));
            if (sent == 1) SendInput(1, new[] { keys[1] }, Marshal.SizeOf(typeof(Input)));
            if (sent != keys.Length) throw Selection.Changed();
        }

        private IntPtr OnKey(int code, IntPtr message, IntPtr data)
        {
            if (code >= 0)
            {
                var key = (KeyEvent)Marshal.PtrToStructure(data, typeof(KeyEvent));
                var down = message.ToInt64() == 0x100 || message.ToInt64() == 0x104;
                if (key.Tag == InputTag)
                {
                    if (key.Key == 0xe7 && !Current) return new IntPtr(1);
                    if (down && key.Key == 0x41 && !Current) return new IntPtr(1);
                    if (down && key.Key == 0x56)
                    {
                        if (!Current || clipboard == null || !clipboard.IsCurrent) return new IntPtr(1);
                        allowedPaste = true;
                    }
                }
                else
                {
                    if (key.Key == 0x1b && acceptsEscape && target.Equals(Target.Current()) &&
                        (escape.Task.IsCompleted || (down && !cancelled)))
                    {
                        cancelled = true;
                        escape.TrySetResult(true);
                        return new IntPtr(1);
                    }
                    if (down) cancelled = true;
                }
            }
            return CallNextHookEx(keyboard, code, message, data);
        }

        private IntPtr OnMouse(int code, IntPtr message, IntPtr data)
        {
            if (code >= 0 && message.ToInt64() != 0x200) cancelled = true;
            return CallNextHookEx(mouse, code, message, data);
        }

        private void OnForeground(IntPtr hook, uint evt, IntPtr window, int objectId, int childId, uint thread, uint timestamp)
        {
            if (window != target.Window) cancelled = true;
        }

        public void Dispose()
        {
            if (keyboard != IntPtr.Zero) UnhookWindowsHookEx(keyboard);
            if (mouse != IntPtr.Zero) UnhookWindowsHookEx(mouse);
            if (foreground != IntPtr.Zero) UnhookWinEvent(foreground);
            keyboard = mouse = foreground = IntPtr.Zero;
        }
    }
}

internal class EditError : Exception
{
    internal EditError(string message) : base(message) { }
}

internal sealed class ClipboardUnavailable : EditError
{
    internal ClipboardUnavailable(string message) : base(message) { }
}
