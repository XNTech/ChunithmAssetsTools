using System.Diagnostics;
using Avalonia.Threading;

namespace ChunithmAssetsTools.Gui.Services;

/// <summary>Writes unexpected errors to a log file so GUI crashes are diagnosable.</summary>
public static class AppLog
{
    private static readonly object Gate = new();
    private static bool _installed;

    public static string LogDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChunithmAssetsTools");

    public static string LogPath => Path.Combine(LogDirectory, "app.log");

    public static void InstallGlobalHandlers()
    {
        if (_installed)
        {
            return;
        }

        _installed = true;

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Write("未处理的应用异常", args.ExceptionObject as Exception);

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Write("未观察到的任务异常", args.Exception);
            args.SetObserved();
        };

        try
        {
            Dispatcher.UIThread.UnhandledException += (_, args) =>
            {
                Write("UI 线程异常", args.Exception);
            };
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    public static void Write(string message, Exception? exception = null)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(LogDirectory);
                var builder = new System.Text.StringBuilder();
                builder.Append('[').Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("] ");
                builder.AppendLine(message);
                if (exception is not null)
                {
                    builder.AppendLine(exception.ToString());
                }

                builder.AppendLine();
                File.AppendAllText(LogPath, builder.ToString());
            }
        }
        catch
        {
            // Logging must never take the application down.
        }
    }
}
