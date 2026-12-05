using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ChunithmAssetsTools.Gui.Services;
using ChunithmAssetsTools.Gui.ViewModels;

namespace ChunithmAssetsTools.Gui.Views;

public partial class AboutView : UserControl
{
    public AboutView()
    {
        InitializeComponent();
    }

    private void OnOpenProject(object? sender, RoutedEventArgs e)
    {
        var url = (DataContext as AboutViewModel)?.ProjectUrl
                  ?? "https://github.com/ChilorXN/ChunithmAssetsTools";

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            AppLog.Write("打开项目主页失败", ex);
        }
    }

    private void OnOpenLogFolder(object? sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(AppLog.LogDirectory);
            if (OperatingSystem.IsWindows())
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{AppLog.LogDirectory}\"",
                    UseShellExecute = true,
                });
            }
            else
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = OperatingSystem.IsMacOS() ? "open" : "xdg-open",
                    Arguments = $"\"{AppLog.LogDirectory}\"",
                    UseShellExecute = false,
                });
            }
        }
        catch (Exception ex)
        {
            AppLog.Write("打开日志文件夹失败", ex);
        }
    }
}
