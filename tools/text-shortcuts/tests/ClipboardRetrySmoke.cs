using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class ClipboardRetrySmoke
{
    private const uint UnicodeText = 13, FileDrop = 15, DibV5 = 17;
    private static readonly uint DelayedFormat = RegisterClipboardFormat("Text Shortcuts delayed screenshot test");
    private static readonly byte[] Metadata = { 5, 12, 19, 26 };

    private sealed class Provider : NativeWindow, IDisposable
    {
        internal int Reads;
        internal bool Unavailable;
        internal Provider() { CreateHandle(new CreateParams()); }
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0305 && (uint)message.WParam.ToInt64() == DelayedFormat)
            {
                Reads++;
                if (!Unavailable && Reads >= 2) Put(DelayedFormat, Metadata);
                return;
            }
            base.WndProc(ref message);
        }
        public void Dispose() { DestroyHandle(); }
    }

    [STAThread]
    private static int Main()
    {
        var exit = 1;
        using (var form = new Form())
        using (var provider = new Provider())
        using (var timer = new Timer { Interval = 20 })
        {
            var window = form.Handle;
            timer.Tick += async (sender, args) =>
            {
                timer.Stop();
                try { await Verify(window, provider); exit = 0; }
                catch (Exception error) { Console.Error.WriteLine(error); }
                finally { Application.ExitThread(); }
            };
            timer.Start();
            Application.Run();
        }
        return exit;
    }

    private static async Task Verify(IntPtr window, Provider provider)
    {
        var marker = "clipboard-retry-" + Guid.NewGuid().ToString("N");
        var original = await ClipboardLease.StageAsync(window, marker, () => true);
        var image = new byte[124 + 8 * 9 * 4];
        using (var writer = new BinaryWriter(new MemoryStream(image)))
        {
            writer.Write(124); writer.Write(8); writer.Write(9);
            writer.Write((ushort)1); writer.Write((ushort)32);
            writer.Write(0); writer.Write(image.Length - 124);
            writer.BaseStream.Position = 124;
            writer.Write(unchecked((int)0xffff00ff));
        }
        try
        {
            await VerifyOrdinaryFormats(window, marker);
            SetFixture(window, provider, marker, image);
            var lease = await ClipboardLease.StageAsync(window, marker + "-temporary", () => true);
            await lease.RestoreAsync();
            if (provider.Reads < 2) throw new Exception("The delayed provider was not retried.");
            CheckBytes(DibV5, image);
            CheckBytes(DelayedFormat, Metadata);
            Console.WriteLine("Delayed screenshot data was retried; image bytes and metadata were restored exactly.");

            provider.Unavailable = true;
            SetFixture(window, provider, marker, image);
            var rejected = false;
            try { await ClipboardLease.StageAsync(window, marker + "-temporary", () => true); }
            catch (EditError) { rejected = true; }
            if (!rejected || provider.Reads != 3 || GetClipboardOwner() != provider.Handle)
                throw new Exception("An unavailable format was not bounded or the clipboard was replaced.");
            CheckBytes(DibV5, image);
            Console.WriteLine("Persistent failure stopped after three snapshots and kept the screenshot clipboard intact.");
        }
        finally
        {
            // Restore the original only while our unique synthetic marker and
            // one of our own windows still own the clipboard.
            if (OpenClipboard(window))
            {
                try
                {
                    var owner = GetClipboardOwner();
                    var pointer = GlobalLock(GetClipboardData(UnicodeText));
                    var text = pointer == IntPtr.Zero ? null : Marshal.PtrToStringUni(pointer);
                    if (pointer != IntPtr.Zero) GlobalUnlock(GetClipboardData(UnicodeText));
                    if ((owner == window || owner == provider.Handle) &&
                        (text == marker || text == marker + "-temporary" || text == marker + "-newer" ||
                         (text == null && CountClipboardFormats() == 0)))
                        typeof(ClipboardLease).GetMethod("RestoreLocked", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(original, null);
                }
                finally { CloseClipboard(); }
            }
            typeof(ClipboardLease).GetMethod("ReleaseBackup", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(original, null);
        }
    }

    private static async Task VerifyOrdinaryFormats(IntPtr window, string marker)
    {
        SetClipboard(window, window, () => { });
        var empty = await ClipboardLease.StageAsync(window, marker + "-temporary", () => GetClipboardOwner() == window);
        await empty.RestoreAsync();
        if (CountClipboardFormats() != 0) throw new Exception("The empty clipboard was not restored.");

        var rtf = RegisterClipboardFormat("Rich Text Format");
        var html = RegisterClipboardFormat("HTML Format");
        var formats = new System.Collections.Generic.Dictionary<uint, byte[]>
        {
            { UnicodeText, Encoding.Unicode.GetBytes(marker + "\0") },
            { rtf, Encoding.ASCII.GetBytes(@"{\rtf1\ansi \b Bold\b0}" + "\0") },
            { html, Encoding.UTF8.GetBytes("<b>Bold</b>\0") },
            { FileDrop, FileDropBytes() },
        };
        SetClipboard(window, window, () =>
        {
            foreach (var format in formats) Put(format.Key, format.Value);
        });
        var rich = await ClipboardLease.StageAsync(window, marker + "-temporary", () => GetClipboardOwner() == window);
        await rich.RestoreAsync();
        foreach (var format in formats) CheckBytes(format.Key, format.Value);

        var replaced = await ClipboardLease.StageAsync(window, marker + "-temporary", () => GetClipboardOwner() == window);
        SetClipboard(window, window, () => Put(UnicodeText, Encoding.Unicode.GetBytes(marker + "-newer\0")));
        await replaced.RestoreAsync();
        CheckBytes(UnicodeText, Encoding.Unicode.GetBytes(marker + "-newer\0"));
        Console.WriteLine("Empty clipboard, text, rich text, HTML, file list and a newer copy were preserved.");
    }

    private static byte[] FileDropBytes()
    {
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write(20); // Header size, followed by point, fNC, and fWide.
            writer.Write(0);
            writer.Write(0);
            writer.Write(0);
            writer.Write(1);
            writer.Write(Encoding.Unicode.GetBytes(typeof(ClipboardRetrySmoke).Assembly.Location + "\0\0"));
            return stream.ToArray();
        }
    }

    private static void SetFixture(IntPtr previousOwner, Provider provider, string marker, byte[] image)
    {
        provider.Reads = 0;
        SetClipboard(previousOwner, provider.Handle, () =>
        {
            Put(UnicodeText, Encoding.Unicode.GetBytes(marker + "\0"));
            Put(DibV5, image);
            SetClipboardData(DelayedFormat, IntPtr.Zero);
        });
    }

    private static void SetClipboard(IntPtr previousOwner, IntPtr owner, Action populate)
    {
        if (!OpenClipboard(owner)) throw new Exception("Synthetic clipboard is busy.");
        try
        {
            if (GetClipboardOwner() != previousOwner) throw new Exception("The clipboard changed during the test.");
            if (!EmptyClipboard()) throw new Exception("Synthetic clipboard could not be set.");
            populate();
        }
        finally { CloseClipboard(); }
    }

    private static void Put(uint format, byte[] bytes)
    {
        var data = GlobalAlloc(0x42, (UIntPtr)bytes.Length);
        var pointer = GlobalLock(data);
        if (pointer == IntPtr.Zero) throw new Exception("Synthetic data allocation failed.");
        Marshal.Copy(bytes, 0, pointer, bytes.Length);
        GlobalUnlock(data);
        if (SetClipboardData(format, data) == IntPtr.Zero) throw new Exception("Synthetic format could not be set.");
    }

    private static void CheckBytes(uint format, byte[] expected)
    {
        if (!OpenClipboard(IntPtr.Zero)) throw new Exception("Synthetic clipboard could not be checked.");
        try
        {
            var handle = GetClipboardData(format);
            var pointer = GlobalLock(handle);
            if (pointer == IntPtr.Zero) throw new Exception("Restored clipboard data is missing for format " + format + ".");
            try
            {
                var actual = new byte[expected.Length];
                Marshal.Copy(pointer, actual, 0, actual.Length);
                if (!actual.SequenceEqual(expected)) throw new Exception("Restored clipboard bytes changed for format " + format + ".");
            }
            finally { GlobalUnlock(handle); }
        }
        finally { CloseClipboard(); }
    }

    [DllImport("user32.dll")] private static extern bool OpenClipboard(IntPtr window);
    [DllImport("user32.dll")] private static extern bool CloseClipboard();
    [DllImport("user32.dll")] private static extern bool EmptyClipboard();
    [DllImport("user32.dll")] private static extern int CountClipboardFormats();
    [DllImport("user32.dll")] private static extern IntPtr GetClipboardOwner();
    [DllImport("user32.dll")] private static extern IntPtr GetClipboardData(uint format);
    [DllImport("user32.dll")] private static extern IntPtr SetClipboardData(uint format, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterClipboardFormat(string name);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalAlloc(uint flags, UIntPtr size);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalLock(IntPtr data);
    [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr data);
}
