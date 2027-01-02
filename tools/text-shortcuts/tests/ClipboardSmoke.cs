using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class ClipboardSmoke
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowStation(string name, uint flags, uint access, IntPtr security);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetProcessWindowStation(IntPtr station);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, uint flags, uint access, IntPtr security);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetThreadDesktop(IntPtr desktop);

    [STAThread]
    private static int Main()
    {
        // Use a private window station so the user's actual clipboard is untouched.
        var station = CreateWindowStation(null, 1, 0x000f037f, IntPtr.Zero);
        if (station == IntPtr.Zero || !SetProcessWindowStation(station))
        {
            Console.Error.WriteLine("SKIP: Windows did not allow a private clipboard station (" + Marshal.GetLastWin32Error() + ").");
            return 77;
        }
        var desktop = CreateDesktop("Tests", IntPtr.Zero, IntPtr.Zero, 0, 0x000f01ff, IntPtr.Zero);
        if (desktop == IntPtr.Zero || !SetThreadDesktop(desktop))
        {
            Console.Error.WriteLine("SKIP: Windows did not allow an isolated clipboard desktop (" + Marshal.GetLastWin32Error() + ").");
            return 77;
        }

        var exit = 1;
        using (var form = new Form())
        using (var timer = new Timer { Interval = 20 })
        {
            var owner = form.Handle;
            timer.Tick += async (sender, args) =>
            {
                timer.Stop();
                try { await Verify(owner); exit = 0; }
                catch (Exception error) { Console.Error.WriteLine(error); }
                finally { Application.ExitThread(); }
            };
            timer.Start();
            Application.Run();
        }
        return exit;
    }

    private static async Task Verify(IntPtr owner)
    {
        const string rich = @"{\rtf1\ansi \b Bold\b0}";
        using (var image = new Bitmap(8, 9))
        {
            var original = new DataObject();
            original.SetData(DataFormats.UnicodeText, "original");
            original.SetData(DataFormats.Rtf, rich);
            original.SetImage(image);
            Clipboard.SetDataObject(original, true);

            var lease = await ClipboardLease.StageAsync(owner, "temporary", () => true);
            if (!lease.IsCurrent || Clipboard.GetText() != "temporary")
                throw new Exception("Temporary paste data was unavailable.");
            await lease.RestoreAsync();
            using (var restored = Clipboard.GetImage())
            {
                if (Clipboard.GetText() != "original" || (string)Clipboard.GetData(DataFormats.Rtf) != rich ||
                    restored == null || restored.Width != image.Width || restored.Height != image.Height)
                    throw new Exception("Rich text or image was not restored.");
            }
        }
        await VerifyDibV5(owner);
        var second = await ClipboardLease.StageAsync(owner, "temporary", () => true);
        Clipboard.SetText("newer user copy");
        await second.RestoreAsync();
        if (Clipboard.GetText() != "newer user copy") throw new Exception("A newer clipboard copy was overwritten.");
        Console.WriteLine("Plain text, RTF, bitmap, DIBV5 and a newer clipboard copy were preserved.");
    }

    private static async Task VerifyDibV5(IntPtr owner)
    {
        const uint dibV5 = 17;
        const int headerBytes = 124;
        var image = new byte[headerBytes + 8 * 9 * 4];
        using (var writer = new BinaryWriter(new MemoryStream(image)))
        {
            writer.Write(headerBytes);
            writer.Write(8);
            writer.Write(9);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write(0);
            writer.Write(image.Length - headerBytes);
            writer.BaseStream.Position = headerBytes + (4 * 8 + 3) * 4;
            writer.Write(Color.Fuchsia.ToArgb());
        }
        if (!OpenClipboard(owner)) throw new Exception("Could not open the test clipboard.");
        try
        {
            if (!EmptyClipboard()) throw new Exception("Could not clear the test clipboard.");
            var data = GlobalAlloc(0x42, (UIntPtr)image.Length);
            var pointer = GlobalLock(data);
            if (pointer == IntPtr.Zero)
            {
                GlobalFree(data);
                throw new Exception("Could not allocate the test image.");
            }
            Marshal.Copy(image, 0, pointer, image.Length);
            GlobalUnlock(data);
            if (SetClipboardData(dibV5, data) == IntPtr.Zero)
            {
                GlobalFree(data);
                throw new Exception("Could not copy the test image.");
            }
        }
        finally { CloseClipboard(); }

        // Some Windows versions advertise a legacy DIB conversion for this
        // image but return no bytes for the conversion.
        var lease = await ClipboardLease.StageAsync(owner, "temporary", () => true);
        await lease.RestoreAsync();
        if (!OpenClipboard(owner)) throw new Exception("Could not read the restored test image.");
        try
        {
            var data = GetClipboardData(dibV5);
            var pointer = GlobalLock(data);
            if (pointer == IntPtr.Zero) throw new Exception("The DIBV5 image was missing.");
            try
            {
                var restored = new byte[image.Length];
                Marshal.Copy(pointer, restored, 0, restored.Length);
                if (!restored.SequenceEqual(image)) throw new Exception("The DIBV5 image changed.");
            }
            finally { GlobalUnlock(data); }
        }
        finally { CloseClipboard(); }
    }

    [DllImport("user32.dll")] private static extern bool OpenClipboard(IntPtr window);
    [DllImport("user32.dll")] private static extern bool CloseClipboard();
    [DllImport("user32.dll")] private static extern bool EmptyClipboard();
    [DllImport("user32.dll")] private static extern IntPtr GetClipboardData(uint format);
    [DllImport("user32.dll")] private static extern IntPtr SetClipboardData(uint format, IntPtr data);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalLock(IntPtr handle);
    [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr handle);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalFree(IntPtr handle);
}
