using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

// Remembers only the three shortcut keys, never text or a history of input.
internal sealed class ShortcutState
{
    private readonly bool[] held = new bool[3];
    private int pending;
    internal int Pending { get { return pending; } }

    internal bool Handle(uint key, bool down, uint modifiers)
    {
        var index = key == 'G' ? 0 : key == 'P' ? 1 : key == 'T' ? 2 : -1;
        if (index < 0) return false;
        if (held[index])
        {
            if (!down) held[index] = false;
            return true; // Consume repeats and the matching release as well.
        }
        if (!down || modifiers != (Native.ModWin | Native.ModShift)) return false;
        held[index] = true;
        if (pending == 0) pending = index + 1;
        return true;
    }

    internal int TakeReady(bool modifiersDown)
    {
        if (modifiersDown || held[0] || held[1] || held[2]) return 0;
        var result = pending;
        pending = 0;
        return result;
    }
}

internal static partial class Native
{
    internal sealed class ShortcutKeys : IDisposable
    {
        private readonly Hook callback;
        private readonly Action<int> invoke;
        private readonly SynchronizationContext editorThread;
        private readonly Control hookWindow;
        private readonly Thread hookThread;
        private readonly ShortcutState state = new ShortcutState();
        private System.Windows.Forms.Timer release;
        private volatile bool disposed;
        private IntPtr hook;
        private Target pressedTarget;

        internal ShortcutKeys(Action<int> invoke)
        {
            this.invoke = invoke;
            editorThread = SynchronizationContext.Current;
            if (editorThread == null) throw new InvalidOperationException("The editor requires a UI synchronization context.");
            callback = OnKey;
            var ready = new TaskCompletionSource<Control>(TaskCreationOptions.RunContinuationsAsynchronously);
            // Windows can silently remove a keyboard hook when its thread
            // stops pumping messages. Keep account and editor work off it.
            hookThread = new Thread(() => RunHook(ready)) { IsBackground = true, Name = "Text Shortcuts keyboard hook" };
            hookThread.SetApartmentState(ApartmentState.STA);
            hookThread.Start();
            hookWindow = ready.Task.GetAwaiter().GetResult();
        }

        private void RunHook(TaskCompletionSource<Control> ready)
        {
            try
            {
                using (var window = new Control())
                using (release = new System.Windows.Forms.Timer { Interval = 15 })
                {
                    // Create the handle on this thread so Dispose can post
                    // the exit request even before the message loop starts.
                    var handle = window.Handle;
                    release.Tick += OnRelease;
                    hook = SetWindowsHookEx(13, callback, GetModuleHandle(null), 0);
                    if (hook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
                    try
                    {
                        ready.SetResult(window);
                        Application.Run();
                    }
                    finally
                    {
                        release.Stop();
                        UnhookWindowsHookEx(hook);
                        hook = IntPtr.Zero;
                    }
                }
            }
            catch (Exception error)
            {
                if (!ready.TrySetException(error)) throw;
            }
        }

        private void OnRelease(object sender, EventArgs args)
        {
            var id = state.TakeReady(ModifiersDown());
            if (id == 0) return;
            release.Stop();
            if (disposed) return;
            var target = pressedTarget;
            // Check focus again once the tray thread is ready to edit.
            editorThread.Post(_ =>
            {
                if (!disposed && target.Equals(Target.Current())) invoke(id);
            }, null);
        }

        private IntPtr OnKey(int code, IntPtr message, IntPtr data)
        {
            if (code >= 0 && !disposed)
            {
                var key = (KeyEvent)Marshal.PtrToStructure(data, typeof(KeyEvent));
                if (key.Tag != InputTag)
                {
                    var down = message.ToInt64() == 0x100 || message.ToInt64() == 0x104;
                    uint modifiers = 0;
                    if (GetAsyncKeyState(0x10) < 0) modifiers |= ModShift;
                    if (GetAsyncKeyState(0x11) < 0) modifiers |= ModControl;
                    if (GetAsyncKeyState(0x12) < 0) modifiers |= ModAlt;
                    if (GetAsyncKeyState(0x5b) < 0 || GetAsyncKeyState(0x5c) < 0) modifiers |= ModWin;
                    var wasPending = state.Pending;
                    if (state.Handle(key.Key, down, modifiers))
                    {
                        if (wasPending == 0 && state.Pending != 0)
                        {
                            pressedTarget = Target.Current();
                            // Windows saw the modifiers but not the consumed
                            // letter. Mask a bare Win release opening Start.
                            var mask = new[] { Key(0x11, false), Key(0x11, true) };
                            SendInput((uint)mask.Length, mask, Marshal.SizeOf(typeof(Input)));
                            release.Start();
                        }
                        return new IntPtr(1);
                    }
                }
            }
            return CallNextHookEx(hook, code, message, data);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            hookWindow.BeginInvoke((Action)Application.ExitThread);
            hookThread.Join();
        }
    }
}
