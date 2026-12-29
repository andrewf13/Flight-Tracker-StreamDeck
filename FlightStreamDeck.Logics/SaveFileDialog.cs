using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace FlightStreamDeck.Logics;

/// <summary>The Windows "Save as" box</summary>
internal static class SaveFileDialog
{
    /// <returns>The chosen path, or null if the person cancelled</returns>
    public static Task<string?> ShowAsync(string fileName)
    {
        var result = new TaskCompletionSource<string?>();
        // The box needs a thread of its own type, which pool threads are not
        var thread = new Thread(() =>
        {
            const int length = 1024;
            var buffer = Marshal.AllocHGlobal(length * 2);
            try
            {
                var name = (fileName + '\0').ToCharArray();
                Marshal.Copy(name, 0, buffer, Math.Min(name.Length, length));
                var options = new OpenFileName
                {
                    size = Marshal.SizeOf<OpenFileName>(),
                    filter = "Images\0*.jpg;*.jpeg;*.png\0\0",
                    file = buffer,
                    maxFile = length,
                    flags = OFN_OVERWRITEPROMPT | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR | OFN_EXPLORER
                };
                result.SetResult(GetSaveFileName(ref options) ? Marshal.PtrToStringUni(buffer) : null);
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return result.Task;
    }

    private const int OFN_OVERWRITEPROMPT = 2, OFN_NOCHANGEDIR = 8, OFN_PATHMUSTEXIST = 0x800, OFN_EXPLORER = 0x80000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct OpenFileName
    {
        public int size;
        public IntPtr owner, instance;
        public string filter;
        public string? customFilter;
        public int maxCustomFilter, filterIndex;
        public IntPtr file;
        public int maxFile;
        public IntPtr fileTitle;
        public int maxFileTitle;
        public string? initialDir, title;
        public int flags;
        public short fileOffset, fileExtension;
        public string? defaultExtension;
        public IntPtr customData, hook;
        public string? templateName;
        public IntPtr reserved;
        public int reservedInt, flagsEx;
    }

    [DllImport("comdlg32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetSaveFileName(ref OpenFileName options);
}
