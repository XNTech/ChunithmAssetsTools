using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using ChunithmAssetsTools.Gui.Views.Dialogs;

namespace ChunithmAssetsTools.Gui.Services;

/// <summary>Wraps file pickers and small modal dialogs for the view models.</summary>
public sealed class DialogService
{
    private readonly UserSettings _settings;

    public DialogService(UserSettings settings)
    {
        _settings = settings;
    }

    public Window? Owner { get; set; }

    public static FilePickerFileType AfbSvoFiles { get; } = new("Chunithm 资源文件 (*.afb; *.svo)")
    {
        Patterns = new[] { "*.afb", "*.svo" },
    };

    public static FilePickerFileType DdsFiles { get; } = new("DDS 纹理 (*.dds)")
    {
        Patterns = new[] { "*.dds" },
    };

    public static FilePickerFileType CsvFiles { get; } = new("CSV 表格 (*.csv)")
    {
        Patterns = new[] { "*.csv" },
    };

    public async Task<IReadOnlyList<string>> PickFilesAsync(
        string title,
        FilePickerFileType fileType,
        bool allowMultiple = true)
    {
        if (Owner is null)
        {
            return [];
        }

        var files = await Owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = allowMultiple,
            FileTypeFilter = new[] { fileType, FilePickerFileTypes.All },
            SuggestedStartLocation = await GetSuggestedFolderAsync(),
        });

        var paths = files.Select(file => file.TryGetLocalPath())
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Cast<string>()
            .ToList();

        RememberFolder(paths.FirstOrDefault());
        return paths;
    }

    public async Task<string?> PickFolderAsync(string title)
    {
        if (Owner is null)
        {
            return null;
        }

        var folders = await Owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            SuggestedStartLocation = await GetSuggestedFolderAsync(),
        });

        var path = folders.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrWhiteSpace(path))
        {
            RememberFolder(path);
        }

        return path;
    }

    public async Task<string?> PickSaveFileAsync(
        string title,
        string suggestedFileName,
        FilePickerFileType fileType)
    {
        if (Owner is null)
        {
            return null;
        }

        var file = await Owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedFileName,
            DefaultExtension = Path.GetExtension(suggestedFileName).TrimStart('.'),
            FileTypeChoices = new[] { fileType },
            SuggestedStartLocation = await GetSuggestedFolderAsync(),
        });

        var path = file?.TryGetLocalPath();
        if (!string.IsNullOrWhiteSpace(path))
        {
            RememberFolder(path);
        }

        return path;
    }

    public async Task ShowMessageAsync(string title, string message)
    {
        if (Owner is null)
        {
            return;
        }

        await MessageDialog.ShowAsync(Owner, title, message, "知道了", cancelText: null);
    }

    public async Task<bool> ConfirmAsync(
        string title,
        string message,
        string okText = "确定",
        string cancelText = "取消",
        bool danger = false,
        bool warning = false)
    {
        if (Owner is null)
        {
            return false;
        }

        return await MessageDialog.ShowAsync(Owner, title, message, okText, cancelText, danger, warning);
    }

    /// <summary>Opens a folder in the platform file manager.</summary>
    public void OpenDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        try
        {
            if (OperatingSystem.IsWindows())
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{path}\"",
                    UseShellExecute = true,
                });
            }
            else
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = OperatingSystem.IsMacOS() ? "open" : "xdg-open",
                    Arguments = $"\"{path}\"",
                    UseShellExecute = false,
                });
            }
        }
        catch (Exception ex)
        {
            AppLog.Write($"打开文件夹失败: {path}", ex);
        }
    }

    /// <summary>Shows a file in the platform file manager (selects it on Windows).</summary>
    public void RevealFile(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            if (OperatingSystem.IsWindows())
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"/select,\"{path}\"",
                    UseShellExecute = true,
                });
            }
            else
            {
                OpenDirectory(Path.GetDirectoryName(path)!);
            }
        }
        catch (Exception ex)
        {
            AppLog.Write($"定位文件失败: {path}", ex);
        }
    }

    private async Task<IStorageFolder?> GetSuggestedFolderAsync()
    {
        if (Owner is null || string.IsNullOrWhiteSpace(_settings.LastFolder) || !Directory.Exists(_settings.LastFolder))
        {
            return null;
        }

        try
        {
            return await Owner.StorageProvider.TryGetFolderFromPathAsync(_settings.LastFolder);
        }
        catch
        {
            return null;
        }
    }

    private void RememberFolder(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        string? folder;
        try
        {
            folder = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
        }
        catch
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(folder))
        {
            _settings.LastFolder = folder;
            _settings.Save();
        }
    }
}
