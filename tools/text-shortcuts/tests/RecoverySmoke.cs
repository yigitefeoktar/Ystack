using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

internal static class RecoverySmoke
{
    private static void WaitFor(Func<bool> condition, string detail)
    {
        var elapsed = Stopwatch.StartNew();
        while (!condition())
        {
            if (elapsed.ElapsedMilliseconds > 6000) throw new Exception(detail);
            Thread.Sleep(25);
        }
    }

    private static int Count(List<int> ids) { lock (ids) return ids.Count; }

    private static int Main(string[] args)
    {
        if (args.Length == 4 && args[0] == "--child")
        {
            using (var stop = EventWaitHandle.OpenExisting(args[1]))
            using (var pulse = EventWaitHandle.OpenExisting(args[2]))
            using (var freeze = EventWaitHandle.OpenExisting(args[3]))
            {
                while (!stop.WaitOne(20)) if (!freeze.WaitOne(0)) pulse.Set();
            }
            return 0;
        }
        var prefix = "Local\\TextShortcutsRecoveryTest." + Guid.NewGuid().ToString("N");
        using (var stop = new EventWaitHandle(false, EventResetMode.ManualReset, prefix + ".Stop"))
        using (var pulse = new EventWaitHandle(false, EventResetMode.AutoReset, prefix + ".Pulse"))
        using (var freeze = new EventWaitHandle(false, EventResetMode.ManualReset, prefix + ".Freeze"))
        {
            var ids = new List<int>();
            var executable = Assembly.GetExecutingAssembly().Location;
            Func<Process> start = () =>
            {
                var child = Process.Start(new ProcessStartInfo(executable,
                    "--child " + prefix + ".Stop " + prefix + ".Pulse " + prefix + ".Freeze")
                { UseShellExecute = false, CreateNoWindow = true });
                lock (ids) ids.Add(child.Id);
                return child;
            };
            // A cold .NET process can take over a second to send its first pulse.
            var timing = new Recovery.Timing { Poll = 25, Stale = 3000, Stable = 4500,
                FirstDelay = 100, MaximumDelay = 200, StopGrace = 2000 };
            var monitor = Task.Run(() => Recovery.Supervise(start, stop, pulse, timing));
            try
            {
                WaitFor(() => Count(ids) == 1, "The initial child did not start.");
                Thread.Sleep(timing.Stale + 300);
                if (Count(ids) != 1) throw new Exception("A responsive app was restarted.");
                int first;
                lock (ids) first = ids[0];
                using (var child = Process.GetProcessById(first))
                {
                    if (!String.Equals(child.MainModule.FileName, executable, StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Unexpected synthetic process path.");
                    child.Kill(); child.WaitForExit(2000);
                }
                WaitFor(() => Count(ids) == 2, "A crashed app was not restarted.");
                Thread.Sleep(150);
                freeze.Set();
                WaitFor(() => Count(ids) == 3, "An unresponsive app was not restarted.");
                freeze.Reset();
                stop.Set();
                if (!monitor.Wait(4000)) throw new Exception("Intentional Exit did not stop supervision.");
                var stoppedCount = Count(ids);
                Thread.Sleep(400);
                if (Count(ids) != stoppedCount) throw new Exception("The app restarted after intentional Exit.");
                Console.WriteLine("Responsive app retained; crash and stalled-heartbeat recovery passed; intentional Exit stayed stopped.");
                return 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error); return 1; }
            finally { stop.Set(); monitor.Wait(5000); }
        }
    }
}
