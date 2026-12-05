using System.Collections.ObjectModel;
using System.Collections.Specialized;
using ChunithmAssetsTools.Core.Analysis;
using ChunithmAssetsTools.Core.Extraction;
using ChunithmAssetsTools.Gui.Models;
using ChunithmAssetsTools.Gui.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChunithmAssetsTools.Gui.ViewModels;

public partial class ExtractViewModel : PageViewModelBase
{
    private readonly DialogService _dialogs;
    private readonly DdsExtractionService _service = new();
    private CancellationTokenSource? _cancellation;
    private IReadOnlyList<string> _lastOutputDirectories = [];

    public ExtractViewModel(DialogService dialogs)
    {
        _dialogs = dialogs;
        Sources.CollectionChanged += OnSourcesChanged;
    }

    public override string Title => "提取 DDS";

    public override string Subtitle => "从 .afb / .svo 资源中提取内嵌纹理，支持批量、文件夹与递归扫描";

    public ObservableCollection<SourceItem> Sources { get; } = [];

    public ObservableCollection<ExtractedFileItem> ExtractedFiles { get; } = [];

    [ObservableProperty]
    private SourceItem? _selectedSource;

    [ObservableProperty]
    private ExtractedFileItem? _selectedExtracted;

    [ObservableProperty]
    private bool _recursive;

    [ObservableProperty]
    private bool _overwriteExisting = true;

    [ObservableProperty]
    private bool _openOutputWhenDone = true;

    [ObservableProperty]
    private bool _useCustomOutput;

    [ObservableProperty]
    private string _customOutputPath = "";

    [ObservableProperty]
    private bool _flattenOutput;

    [ObservableProperty]
    private bool _hasResults;

    [ObservableProperty]
    private string _summaryText = "尚未开始提取";

    [ObservableProperty]
    private string _sourceCountText = "0 项";

    public bool HasSources => Sources.Count > 0;

    public bool CanStart => !IsBusy && Sources.Count > 0;

    public bool CanCancel => IsBusy;

    [RelayCommand]
    private async Task AddFilesAsync()
    {
        var paths = await _dialogs.PickFilesAsync("添加 .afb / .svo 文件", DialogService.AfbSvoFiles, allowMultiple: true);
        AddSources(paths);
    }

    [RelayCommand]
    private async Task AddFolderAsync()
    {
        var folder = await _dialogs.PickFolderAsync("添加资源文件夹");
        if (!string.IsNullOrWhiteSpace(folder))
        {
            AddSources([folder]);
        }
    }

    [RelayCommand]
    private void RemoveSource(SourceItem? item)
    {
        if (item is not null)
        {
            Sources.Remove(item);
        }
    }

    [RelayCommand]
    private void ClearSources()
    {
        Sources.Clear();
        ExtractedFiles.Clear();
        HasResults = false;
        SummaryText = "尚未开始提取";
        Preview.Reset();
    }

    [RelayCommand]
    private async Task BrowseOutputAsync()
    {
        var folder = await _dialogs.PickFolderAsync("选择输出文件夹");
        if (!string.IsNullOrWhiteSpace(folder))
        {
            CustomOutputPath = folder;
            UseCustomOutput = true;
        }
    }

    [RelayCommand]
    private void ClearResults()
    {
        ExtractedFiles.Clear();
        HasResults = false;
        SummaryText = "尚未开始提取";
        Preview.Reset();
    }

    [RelayCommand]
    private void OpenOutputFolder()
    {
        var directory = SelectedExtracted is not null
            ? Path.GetDirectoryName(SelectedExtracted.FullPath)
            : _lastOutputDirectories.FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(directory))
        {
            _dialogs.OpenDirectory(directory);
        }
        else
        {
            Log(LogLevel.Warning, "还没有可打开的输出目录");
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        if (_cancellation is { IsCancellationRequested: false })
        {
            _cancellation.Cancel();
            StatusText = "正在取消...";
        }
    }

    [RelayCommand]
    private async Task StartExtractAsync()
    {
        if (!CanStart)
        {
            return;
        }

        if (UseCustomOutput)
        {
            if (string.IsNullOrWhiteSpace(CustomOutputPath))
            {
                await _dialogs.ShowMessageAsync("缺少输出目录", "已启用自定义输出目录，请先选择或输入一个目录。");
                return;
            }

            try
            {
                Directory.CreateDirectory(CustomOutputPath);
            }
            catch (Exception ex)
            {
                await _dialogs.ShowMessageAsync("输出目录无效", $"无法创建输出目录：\n{ex.Message}");
                return;
            }
        }

        ExtractedFiles.Clear();
        HasResults = false;
        Progress = 0;
        IsBusy = true;
        StatusText = "正在准备提取...";
        ClearLog();
        Log(LogLevel.Info, $"开始处理 {Sources.Count} 个源路径");

        _cancellation = new CancellationTokenSource();
        var cancellationToken = _cancellation.Token;

        var options = new DdsExtractionOptions
        {
            Recursive = Recursive,
            OutputDirectory = UseCustomOutput ? CustomOutputPath : null,
            FlattenOutput = UseCustomOutput && FlattenOutput,
            OverwriteExisting = OverwriteExisting,
        };

        var progress = new Progress<DdsExtractionProgress>(value =>
        {
            Progress = value.Percent;
            StatusText = value.Message;
        });

        try
        {
            var sources = Sources.Select(source => source.Path).ToArray();
            var result = await Task.Run(
                () => _service.Extract(sources, options, progress, cancellationToken),
                cancellationToken);

            foreach (var extracted in result.ExtractedFiles)
            {
                ExtractedFiles.Add(new ExtractedFileItem(extracted));
            }

            _lastOutputDirectories = result.OutputDirectories.ToArray();
            HasResults = ExtractedFiles.Count > 0;

            foreach (var inputError in result.InputErrors)
            {
                Log(LogLevel.Error, inputError);
            }

            foreach (var file in result.Files)
            {
                if (!file.Success)
                {
                    Log(LogLevel.Error, $"{file.FileName}: {file.Error}");
                    continue;
                }

                foreach (var warning in file.Warnings)
                {
                    Log(LogLevel.Warning, $"{file.FileName}: {warning}");
                }

                if (file.Extracted.Count > 0)
                {
                    Log(
                        LogLevel.Success,
                        $"{file.FileName}: 提取 {file.Extracted.Count} 个 DDS，共 {DdsByteSize.Format(file.Extracted.Sum(x => (long)x.Length))}");
                }
            }

            SummaryText = result.TotalFiles > 0
                ? $"完成：{result.SuccessfulFiles}/{result.TotalFiles} 个文件，{result.TotalDds} 个 DDS"
                : "没有找到可处理的文件";
            StatusText = SummaryText;
            Progress = 100;

            if (result.FailedFiles > 0)
            {
                Log(LogLevel.Warning, $"有 {result.FailedFiles} 个文件处理失败，请查看日志");
            }

            if (result.TotalFiles == 0)
            {
                Log(LogLevel.Warning, "没有找到可处理的 .afb / .svo 文件");
            }
            else
            {
                Log(LogLevel.Success, SummaryText);
            }

            if (ExtractedFiles.Count > 0)
            {
                SelectedExtracted = ExtractedFiles[0];
            }
            else
            {
                Preview.Reset("没有提取到 DDS 纹理");
            }

            if (OpenOutputWhenDone)
            {
                var directory = _lastOutputDirectories.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    _dialogs.OpenDirectory(directory);
                }
            }
        }
        catch (OperationCanceledException)
        {
            StatusText = "已取消";
            Log(LogLevel.Warning, "提取已取消");
        }
        catch (Exception ex)
        {
            StatusText = "提取失败";
            Log(LogLevel.Error, $"提取失败: {ex.Message}");
            AppLog.Write("提取失败", ex);
            await _dialogs.ShowMessageAsync("提取失败", ex.Message);
        }
        finally
        {
            IsBusy = false;
            _cancellation?.Dispose();
            _cancellation = null;
        }
    }

    public override Task HandleDropAsync(IReadOnlyList<string> paths)
    {
        AddSources(paths);
        return Task.CompletedTask;
    }

    partial void OnSelectedExtractedChanged(ExtractedFileItem? value)
    {
        if (value is null)
        {
            Preview.Reset();
            return;
        }

        _ = Preview.LoadFileAsync(value.FullPath);
    }

    partial void OnUseCustomOutputChanged(bool value)
    {
        if (value && string.IsNullOrWhiteSpace(CustomOutputPath))
        {
            StatusText = "请选择输出目录";
        }
    }

    protected override void OnBusyStateChanged()
    {
        OnPropertyChanged(nameof(CanStart));
        OnPropertyChanged(nameof(CanCancel));
    }

    private void AddSources(IEnumerable<string> paths)
    {
        var added = 0;
        var ignored = 0;

        foreach (var rawPath in paths)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                continue;
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(rawPath.Trim().Trim('"'));
            }
            catch (Exception ex)
            {
                Log(LogLevel.Warning, $"无效路径: {rawPath} ({ex.Message})");
                ignored++;
                continue;
            }

            if (Sources.Any(source => string.Equals(source.Path, fullPath, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (Directory.Exists(fullPath))
            {
                Sources.Add(new SourceItem { Path = fullPath, IsDirectory = true });
                added++;
            }
            else if (File.Exists(fullPath))
            {
                if (!IsContainerFile(fullPath))
                {
                    Log(LogLevel.Warning, $"已忽略不支持的文件: {Path.GetFileName(fullPath)}");
                    ignored++;
                    continue;
                }

                Sources.Add(new SourceItem { Path = fullPath, IsDirectory = false });
                added++;
            }
            else
            {
                Log(LogLevel.Warning, $"路径不存在: {fullPath}");
                ignored++;
            }
        }

        if (added > 0)
        {
            Log(LogLevel.Info, $"已添加 {added} 个源{(ignored > 0 ? $"，忽略 {ignored} 项" : string.Empty)}");
        }
    }

    private void OnSourcesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SourceCountText = $"{Sources.Count} 项";
        OnPropertyChanged(nameof(HasSources));
        OnPropertyChanged(nameof(CanStart));
    }

    private static bool IsContainerFile(string path)
    {
        var extension = Path.GetExtension(path);
        return string.Equals(extension, ".afb", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".svo", StringComparison.OrdinalIgnoreCase);
    }
}
