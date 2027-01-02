using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

// Back up actual clipboard handles while holding the Win32 clipboard lock.
// A sequence and owner check under the same lock protect a newer user copy.
internal sealed class ClipboardLease
{
    private const uint UnicodeText = 13;
    private const uint Bitmap = 2, MetafilePicture = 3, Dib = 8, Palette = 9, EnhancedMetafile = 14, DibV5 = 17;
    private const uint DisplayBitmap = 0x82, DisplayMetafilePicture = 0x83, DisplayEnhancedMetafile = 0x8e;
    // A large screenshot can have several lossless representations at once.
    private const long MaximumBytes = 256 * 1024 * 1024;
    private readonly IntPtr window;
    private readonly List<Format> backup = new List<Format>();
    private uint sequence;
    private bool installed;

    internal bool IsCurrent { get { return GetClipboardOwner() == window && Sequence == sequence; } }
    private static uint Sequence { get { return GetClipboardSequenceNumber(); } }

    private sealed class Format : IDisposable
    {
        internal readonly uint Id;
        internal IntPtr Data;

        internal Format(uint id, IntPtr data) { Id = id; Data = data; }

        internal bool Put()
        {
            if (SetClipboardData(Id, Data) == IntPtr.Zero) return false;
            Data = IntPtr.Zero; // Ownership passed to Windows.
            return true;
        }

        public void Dispose()
        {
            if (Data == IntPtr.Zero) return;
            if (Id == Bitmap || Id == Palette || Id == DisplayBitmap) DeleteObject(Data);
            else if (Id == EnhancedMetafile || Id == DisplayEnhancedMetafile) DeleteEnhMetaFile(Data);
            else if (Id == MetafilePicture || Id == DisplayMetafilePicture)
            {
                var pointer = GlobalLock(Data);
                if (pointer != IntPtr.Zero)
                {
                    try { DeleteMetaFile(((MetafileData)Marshal.PtrToStructure(pointer, typeof(MetafileData))).Handle); }
                    finally { GlobalUnlock(Data); }
                }
                GlobalFree(Data);
            }
            else GlobalFree(Data);
            Data = IntPtr.Zero;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MetafileData
    {
        internal int MappingMode, Width, Height;
        internal IntPtr Handle;
    }

    internal static async Task<ClipboardLease> StageAsync(IntPtr window, string text, Func<bool> safe)
    {
        var lease = new ClipboardLease(window);
        var snapshotFailures = 0;
        for (int attempt = 0; attempt < 20; attempt++)
        {
            if (!safe()) throw Selection.Changed();
            if (OpenClipboard(window))
            {
                SnapshotFailure failure = null;
                try { lease.Install(text); }
                catch (SnapshotFailure error) { failure = error; }
                finally { CloseClipboard(); }
                if (failure == null)
                {
                    // Windows can synthesize additional text formats on close.
                    lease.sequence = Sequence;
                    return lease;
                }
                // A failed snapshot has released all of its copies and has
                // not emptied the clipboard. Release the lock so the source
                // app can finish rendering before taking a fresh snapshot.
                if (lease.installed) throw new EditError(failure.Message);
                if (!failure.Retryable || ++snapshotFailures >= 3)
                    throw new ClipboardUnavailable(failure.Message);
                await Task.Delay(100);
                continue;
            }
            await Task.Delay(25);
        }
        throw new ClipboardUnavailable("The clipboard is busy.");
    }

    private ClipboardLease(IntPtr window) { this.window = window; }

    private void Install(string text)
    {
        var staged = new List<Format>();
        try
        {
            long total = 0;
            uint id = 0;
            var hadOleMetadata = false;
            var unreadable = new List<uint>();
            while (true)
            {
                SetLastError(0);
                id = EnumClipboardFormats(id);
                if (id == 0)
                {
                    if (Marshal.GetLastWin32Error() != 0) throw Unsupported(0, true);
                    break;
                }
                var nativeHandle = id == Bitmap || id == Palette || id == EnhancedMetafile ||
                    id == DisplayBitmap || id == DisplayEnhancedMetafile;
                // Owner-drawn, private, OLE virtual files and opaque handles
                // cannot be safely reconstructed as ordinary clipboard data.
                var name = FormatName(id);
                if (name == "DataObject" || name == "Ole Private Data")
                {
                    // These describe the live OLE provider. Windows builds its
                    // own metadata for the restored public data as needed.
                    hadOleMetadata = true;
                    continue;
                }
                if (id == 0x80 || (id >= 0x200 && id < 0xc000) ||
                    name == "FileContents" || name == "Embed Source" || name == "Embedded Object" || name == "Link Source")
                    throw Unsupported(id);
                var source = GetClipboardData(id);
                if (source == IntPtr.Zero)
                {
                    unreadable.Add(id);
                    continue;
                }
                if (!nativeHandle)
                {
                    var size = GlobalSize(source).ToUInt64();
                    if (size == 0) throw Unsupported(id, true);
                    if (size > (ulong)(MaximumBytes - total)) throw Unsupported(id);
                    total += (long)size;
                }
                var baseFormat = id == DisplayBitmap ? Bitmap : id == DisplayMetafilePicture ? MetafilePicture : id;
                var copy = id == EnhancedMetafile || id == DisplayEnhancedMetafile
                    ? CopyEnhMetaFile(source, null)
                    : OleDuplicateData(source, (ushort)baseFormat, 0);
                if (copy == IntPtr.Zero) throw Unsupported(id, true);
                backup.Add(new Format(id, copy));
            }
            if (hadOleMetadata && backup.Count == 0) throw Unsupported(0, true);
            foreach (var missing in unreadable)
                if (!HasImageSource(missing)) throw Unsupported(missing, true);

            // Match normal Windows paste line endings, keeping the model's
            // whitespace and leaving no copy in clipboard history or sync.
            var windowsText = Native.WindowsLineEndings(text);
            staged.Add(Allocate(UnicodeText, Encoding.Unicode.GetBytes(windowsText + "\0")));
            foreach (var name in new[] { "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard", "ExcludeClipboardContentFromMonitorProcessing" })
                staged.Add(Allocate(RegisterClipboardFormat(name), new byte[4]));
            if (!EmptyClipboard()) throw new EditError("Windows could not prepare the clipboard.");
            installed = true;
            foreach (var format in staged)
                if (!format.Put()) throw new EditError("Windows could not prepare the clipboard.");
        }
        catch
        {
            if (installed)
            {
                try { RestoreLocked(); }
                finally { ReleaseBackup(); }
            }
            else ReleaseBackup();
            throw;
        }
        finally
        {
            foreach (var format in staged) format.Dispose();
        }
    }

    private bool HasImageSource(uint missing)
    {
        // EnumClipboardFormats lists Windows conversions even when a specific
        // conversion cannot be rendered. Keep every readable format and accept
        // an unreadable conversion only when its source representation is saved.
        switch (missing)
        {
            case Bitmap:
            case Palette:
                return backup.Exists(format => format.Id == Dib || format.Id == DibV5);
            case Dib:
                return backup.Exists(format => format.Id == Bitmap || format.Id == DibV5);
            case DibV5:
                return backup.Exists(format => format.Id == Bitmap || format.Id == Dib);
            case MetafilePicture:
                return backup.Exists(format => format.Id == EnhancedMetafile);
            case EnhancedMetafile:
                return backup.Exists(format => format.Id == MetafilePicture);
            default:
                return false;
        }
    }

    internal async Task RestoreAsync()
    {
        try
        {
            for (int attempt = 0; attempt < 80; attempt++)
            {
                if (Sequence != sequence || GetClipboardOwner() != window) return;
                if (OpenClipboard(window))
                {
                    try
                    {
                        if (Sequence == sequence && GetClipboardOwner() == window) RestoreLocked();
                    }
                    finally { CloseClipboard(); }
                    return;
                }
                await Task.Delay(25);
            }
            throw new EditError("Another app kept the clipboard locked, so Windows could not restore it.");
        }
        finally { ReleaseBackup(); }
    }

    private void RestoreLocked()
    {
        if (!EmptyClipboard()) throw new EditError("Windows could not restore the previous clipboard.");
        var restored = true;
        foreach (var item in backup) restored &= item.Put();
        if (!restored) throw new EditError("Windows could not restore every clipboard format.");
    }

    private void ReleaseBackup()
    {
        foreach (var item in backup) item.Dispose();
        backup.Clear();
    }

    private static Format Allocate(uint id, byte[] data)
    {
        if (id == 0) throw Unsupported();
        var handle = GlobalAlloc(0x42, (UIntPtr)data.Length);
        if (handle == IntPtr.Zero) throw Unsupported();
        var pointer = GlobalLock(handle);
        if (pointer == IntPtr.Zero)
        {
            GlobalFree(handle);
            throw Unsupported();
        }
        try { Marshal.Copy(data, 0, pointer, data.Length); }
        finally { GlobalUnlock(handle); }
        return new Format(id, handle);
    }

    private static string FormatName(uint id)
    {
        if (id < 0xc000) return String.Empty;
        var name = new StringBuilder(256);
        GetClipboardFormatName(id, name, name.Capacity);
        return name.ToString();
    }

    private sealed class SnapshotFailure : Exception
    {
        internal readonly bool Retryable;
        internal SnapshotFailure(string message, bool retryable) : base(message) { Retryable = retryable; }
    }

    private static SnapshotFailure Unsupported(uint format = 0, bool retryable = false)
    {
        var name = FormatName(format);
        var detail = name.Length > 0 ? " (" + name + ")" : format == 0 ? "" : " (Windows format " + format + ")";
        return new SnapshotFailure("Windows could not preserve a clipboard format" + detail +
            ".", retryable);
    }

    [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] private static extern IntPtr GetClipboardOwner();
    [DllImport("user32.dll", SetLastError = true)] private static extern bool OpenClipboard(IntPtr window);
    [DllImport("user32.dll")] private static extern bool CloseClipboard();
    [DllImport("user32.dll")] private static extern bool EmptyClipboard();
    [DllImport("user32.dll", SetLastError = true)] private static extern uint EnumClipboardFormats(uint format);
    [DllImport("user32.dll")] private static extern IntPtr GetClipboardData(uint format);
    [DllImport("user32.dll")] private static extern IntPtr SetClipboardData(uint format, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterClipboardFormat(string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClipboardFormatName(uint format, StringBuilder name, int length);
    [DllImport("kernel32.dll")] private static extern void SetLastError(uint error);
    [DllImport("kernel32.dll")] private static extern UIntPtr GlobalSize(IntPtr handle);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalLock(IntPtr handle);
    [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr handle);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalFree(IntPtr handle);
    [DllImport("ole32.dll")] private static extern IntPtr OleDuplicateData(IntPtr source, ushort format, uint flags);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr data);
    [DllImport("gdi32.dll")] private static extern bool DeleteEnhMetaFile(IntPtr data);
    [DllImport("gdi32.dll")] private static extern bool DeleteMetaFile(IntPtr data);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr CopyEnhMetaFile(IntPtr data, string path);
}
