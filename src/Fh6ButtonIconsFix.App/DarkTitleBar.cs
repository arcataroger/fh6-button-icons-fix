using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Fh6ButtonIconsFix.App;

/// <summary>Asks Windows for a dark title bar so it matches the theme. Failures (older Windows) are ignored.</summary>
internal static class DarkTitleBar
{
    private const int UseImmersiveDarkMode = 20; // DWMWA_USE_IMMERSIVE_DARK_MODE

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static void Apply(Window window) =>
        window.SourceInitialized += (_, _) =>
        {
            try
            {
                var value = 1;
                DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, UseImmersiveDarkMode, ref value, sizeof(int));
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                // Cosmetic only.
            }
        };
}
