using Avalonia;
using ChunithmAssetsTools.Gui.Services;

namespace ChunithmAssetsTools.Gui;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppLog.InstallGlobalHandlers();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, also used by the visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .ConfigureFonts(fontManager => fontManager.AddFontCollection(new GuiFontCollection()))
            .LogToTrace();
}
