using System;
using System.Threading;
using System.Windows.Forms;

internal static class ShortcutSmoke
{
    private static void Check(bool condition, string detail)
    {
        if (!condition) throw new Exception(detail);
    }

    [STAThread]
    private static int Main()
    {
        try
        {
            var chord = Native.ModWin | Native.ModShift;
            uint[] keys = { 'G', 'P', 'T' };
            for (var index = 0; index < keys.Length; index++)
            {
                var state = new ShortcutState();
                Check(state.Handle(keys[index], true, chord), "The exact shortcut was not consumed.");
                Check(state.Handle(keys[index], true, chord), "A held shortcut leaked an autorepeat.");
                Check(state.TakeReady(true) == 0, "The edit started before modifier release.");
                Check(state.Handle(keys[index], false, 0), "The shortcut release leaked after modifiers were released first.");
                Check(state.TakeReady(false) == index + 1, "The wrong mode was dispatched.");
                Check(state.TakeReady(false) == 0, "A shortcut dispatched twice.");
            }
            foreach (var modifiers in new uint[] { 0, Native.ModWin, Native.ModShift,
                chord | Native.ModAlt, chord | Native.ModControl,
                Native.ModControl | Native.ModAlt | Native.ModShift })
            {
                foreach (var key in keys)
                {
                    var state = new ShortcutState();
                    Check(!state.Handle(key, true, modifiers) && !state.Handle(key, false, modifiers),
                        "A different shortcut was captured.");
                    Check(state.TakeReady(false) == 0, "An unrelated key invoked a mode.");
                }
            }
            var other = new ShortcutState();
            Check(!other.Handle('A', true, chord), "An unrelated letter was captured.");
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            // Exercise startup and teardown twice to catch a hook that
            // leaves its message loop running after disposal.
            for (var attempt = 0; attempt < 2; attempt++)
                using (var hook = new Native.ShortcutKeys(id => { throw new Exception("Unexpected shortcut during setup test."); })) { }
            Console.WriteLine("Exclusive G/P/T routing, repeat suppression, release order, preserved Win+P/Win+T and extra modifiers passed. Keyboard hook installed and disposed.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
