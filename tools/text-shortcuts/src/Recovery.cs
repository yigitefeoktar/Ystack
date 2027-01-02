using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading;
using Microsoft.Win32;

internal static class Recovery
{
    private const string Prefix = "Local\\WindowsTextShortcuts.";

    internal sealed class Timing
    {
        internal int Poll = 1000, Stale = 20000, Stable = 60000;
        internal int FirstDelay = 1000, MaximumDelay = 30000, StopGrace = 45000;
    }

    internal static int RunSupervisor(string executable)
    {
        bool first;
        using (var single = new Mutex(true, Prefix + "Supervisor", out first))
        {
            if (!first) return 0;
            using (var stop = new EventWaitHandle(false, EventResetMode.ManualReset, Prefix + "Stop"))
            using (var pulse = new EventWaitHandle(false, EventResetMode.AutoReset, Prefix + "Pulse"))
            {
                stop.Reset();
                return Supervise(() => Process.Start(new ProcessStartInfo(executable, "--tray")
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    WorkingDirectory = System.IO.Path.GetDirectoryName(executable)
                }), stop, pulse, new Timing());
            }
        }
    }

    // This monitor has no editor access and never stores or replays a request.
    internal static int Supervise(Func<Process> start, EventWaitHandle stop, EventWaitHandle pulse, Timing timing)
    {
        var delay = timing.FirstDelay;
        var clock = Stopwatch.StartNew();
        while (!stop.WaitOne(0))
        {
            Process child = null;
            var started = clock.ElapsedMilliseconds;
            try
            {
                pulse.Reset();
                child = start();
                if (child == null) throw new InvalidOperationException("App did not start.");
                var lastPulse = clock.ElapsedMilliseconds;
                var lastPoll = lastPulse;
                long stopping = -1;
                while (!child.WaitForExit(timing.Poll))
                {
                    var now = clock.ElapsedMilliseconds;
                    // Give the UI a fresh grace period after sleep or hibernation.
                    if (now - lastPoll > timing.Stale) lastPulse = now;
                    lastPoll = now;
                    if (pulse.WaitOne(0)) lastPulse = now;
                    if (stop.WaitOne(0))
                    {
                        if (stopping < 0) stopping = now;
                        if (now - stopping < timing.StopGrace) continue;
                        if (Kill(child)) break;
                        continue;
                    }
                    if (now - lastPulse > timing.Stale)
                    {
                        if (Kill(child)) break;
                    }
                }
                // A surviving older instance already owns the tray mutex.
                if (child.HasExited && child.ExitCode == 10) return 0;
            }
            catch (Win32Exception) { }
            catch (InvalidOperationException) { }
            finally { if (child != null) child.Dispose(); }

            if (stop.WaitOne(0)) return 0;
            if (clock.ElapsedMilliseconds - started >= timing.Stable) delay = timing.FirstDelay;
            if (stop.WaitOne(delay)) return 0;
            delay = (int)Math.Min((long)timing.MaximumDelay, (long)delay * 2);
        }
        return 0;
    }

    private static bool Kill(Process process)
    {
        try
        {
            if (!process.HasExited) process.Kill();
            return process.WaitForExit(5000);
        }
        catch (InvalidOperationException) { return true; }
        catch (Win32Exception) { return false; }
    }

    internal static int RequestStop()
    {
        try { using (var stop = EventWaitHandle.OpenExisting(Prefix + "Stop")) stop.Set(); }
        catch (WaitHandleCannotBeOpenedException) { }
        return 0;
    }

    internal sealed class Session : IDisposable
    {
        private readonly EventWaitHandle stop, pulse;
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 1000 };

        internal Session()
        {
            stop = EventWaitHandle.OpenExisting(Prefix + "Stop");
            try { pulse = EventWaitHandle.OpenExisting(Prefix + "Pulse"); }
            catch { stop.Dispose(); throw; }
            SystemEvents.SessionEnding += OnSessionEnding;
        }

        internal void Start(Action exit)
        {
            pulse.Set();
            timer.Tick += (sender, args) =>
            {
                pulse.Set();
                if (stop.WaitOne(0)) exit();
            };
            timer.Start();
        }

        internal void Stop() { stop.Set(); }

        private void OnSessionEnding(object sender, SessionEndingEventArgs args) { Stop(); }

        public void Dispose()
        {
            SystemEvents.SessionEnding -= OnSessionEnding;
            timer.Dispose();
            stop.Dispose();
            pulse.Dispose();
        }
    }
}
