using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Broiler.Native.Windows;

namespace Broiler.UI.RichEdit.Win32.Demo;

[SupportedOSPlatform("windows7.0")]
internal static class Program
{
    [STAThread]
    private static int Main()
    {
        _ = WindowNative.SetProcessDpiAwarenessContext(new IntPtr(-4)); // PER_MONITOR_AWARE_V2, best effort.

        try
        {
            using var window = new RichEditDemoWindow();
            return window.Run();
        }
        catch (Exception ex)
        {
            WindowNative.MessageBox(IntPtr.Zero, ex.ToString(), "Broiler.UI RichEdit Win32 Demo", MbIconError | MbOk);
            return 1;
        }
    }

    private const uint MbOk = 0x00000000;
    private const uint MbIconError = 0x00000010;
}
