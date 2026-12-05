using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

namespace ChunithmAssetsTools.Gui.Services;

/// <summary>Applies the Windows immersive dark title bar so it matches the app theme.</summary>
public static class WindowTheme
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaUseImmersiveDarkModeLegacy = 19;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static void Apply(Window window)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            var handle = window.TryGetPlatformHandle();
            if (handle is null)
            {
                return;
            }

            var isDark = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
            var value = isDark ? 1 : 0;
            var result = DwmSetWindowAttribute(handle.Handle, DwmwaUseImmersiveDarkMode, ref value, sizeof(int));
            if (result != 0)
            {
                DwmSetWindowAttribute(handle.Handle, DwmwaUseImmersiveDarkModeLegacy, ref value, sizeof(int));
            }
        }
        catch (Exception ex)
        {
            AppLog.Write("应用标题栏主题失败", ex);
        }
    }
}
