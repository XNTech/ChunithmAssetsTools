using System.Collections.ObjectModel;
using ChunithmAssetsTools.Core.Analysis;
using ChunithmAssetsTools.Gui.Models;
using ChunithmAssetsTools.Gui.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChunithmAssetsTools.Gui.ViewModels;

public partial class AnalyzeViewModel : PageViewModelBase
{
    private readonly DialogService _dialogs;
    private readonly DdsAnalysisService _service = new();
    private CancellationTokenSource? _cancellation;
    private string? _lastCsvPath;
    private bool _isRefreshingFilter;

    public AnalyzeViewModel(DialogService dialogs)
    {
        _dialogs = dialogs;
    }

    public override string Title => "分析编码";

    public override string Subtitle => "批量分析 DDS 的编码格式、分辨率与 Mipmap，并导出 manifest.csv";

    public ObservableCollection<AnalysisRowItem> AllRows { get; } = [];

    public ObservableCollection<AnalysisRowItem> FilteredRows { get; } = [];

    public ObservableCollection<EncodingCountItem> EncodingSummary { get; } = [];

    [ObservableProperty]
    private string _folderPath = "";

    [ObservableProperty]
    private bool _recursive = true;

    [ObservableProperty]
    private string _filterText = "";

    [ObservableProperty]
    private AnalysisRowItem? _selectedRow;

    [ObservableProperty]
    private bool _hasResults;

    [ObservableProperty]
    private bool _isListEmpty = true;

    [ObservableProperty]
    private string _emptyMessage = "选择包含 .dds 文件的文件夹开始分析";

    [ObservableProperty]
    private string _summaryText = "尚未分析";

    [ObservableProperty]
    private string _countText = "0 个文件";

    [ObservableProperty]
    private string _lastCsvPathText = "";

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _successCount;

    [ObservableProperty]
    private int _errorCount;

    [ObservableProperty]
    private int _encodingCount;

    public bool CanAnalyze => !IsBusy && !string.IsNullOrWhiteSpace(FolderPath) && Directory.Exists(FolderPath);

    public bool CanCancel => IsBusy;

    public bool CanExport => !IsBusy && AllRows.Count > 0;

    public bool HasCsv => !string.IsNullOrWhiteSpace(_lastCsvPath) && File.Exists(_lastCsvPath);

    [RelayCommand]
    private async Task BrowseFolderAsync()
    {
        var folder = await _dialogs.PickFolderAsync("选择包含 DDS 文件的文件夹");
        if (!string.IsNullOrWhiteSpace(folder))
        {
            FolderPath = folder;
        }
    }

    [RelayCommand]
    private void OpenFolder()
    {
        if (Directory.Exists(FolderPath))
        {
            _dialogs.OpenDirectory(FolderPath);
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
    private async Task StartAnalyzeAsync()
    {
        if (!CanAnalyze)
        {
            await _dialogs.ShowMessageAsync("无法分析", "请选择一个存在的文件夹。");
            return;
        }

        AllRows.Clear();
        FilteredRows.Clear();
        EncodingSummary.Clear();
        TotalCount = 0;
        SuccessCount = 0;
        ErrorCount = 0;
        EncodingCount = 0;
        HasResults = false;
        Preview.Reset("分析完成后选择文件以预览");
        Progress = 0;
        IsBusy = true;
        StatusText = "正在扫描 DDS 文件...";
        ClearLog();
        Log(LogLevel.Info, $"开始分析: {FolderPath}");

        _cancellation = new CancellationTokenSource();
        var cancellationToken = _cancellation.Token;
        var progress = new Progress<DdsAnalysisProgress>(value =>
        {
            Progress = value.Percent;
            StatusText = value.Message;
        });

        try
        {
            var folder = FolderPath;
            var recursive = Recursive;
            var result = await Task.Run(
                () => _service.Analyze(folder, recursive, progress, cancellationToken),
                cancellationToken);

            foreach (var record in result.Records)
            {
                AllRows.Add(new AnalysisRowItem(record));
            }

            TotalCount = result.TotalCount;
            SuccessCount = result.SuccessCount;
            ErrorCount = result.ErrorCount;
            EncodingCount = result.EncodingSummary.Count;

            foreach (var summary in result.EncodingSummary)
            {
                EncodingSummary.Add(new EncodingCountItem(summary.Encoding, summary.Count));
            }

            RefreshFilter();
            HasResults = AllRows.Count > 0;
            SummaryText = result.TotalCount > 0
                ? $"分析完成：{result.TotalCount} 个文件，成功 {result.SuccessCount}，失败 {result.ErrorCount}"
                : "没有找到 .dds 文件";
            StatusText = SummaryText;
            Progress = 100;
            Log(result.ErrorCount > 0 ? LogLevel.Warning : LogLevel.Success, SummaryText);

            foreach (var error in result.Records.Where(record => record.IsError).Take(12))
            {
                Log(LogLevel.Error, $"{error.RelativePath}: {error.Error}");
            }

            if (result.TotalCount > 0)
            {
                _lastCsvPath = Path.Combine(result.RootDirectory, "manifest.csv");
                try
                {
                    DdsCsvWriter.Write(_lastCsvPath, result.Records);
                    LastCsvPathText = $"已生成 {_lastCsvPath}";
                    Log(LogLevel.Success, $"CSV 已保存: {_lastCsvPath}");
                }
                catch (Exception ex)
                {
                    LastCsvPathText = "";
                    _lastCsvPath = null;
                    Log(LogLevel.Warning, $"自动生成 CSV 失败: {ex.Message}");
                }

                OnPropertyChanged(nameof(HasCsv));
                SelectedRow = FilteredRows.FirstOrDefault(row => !row.IsError)
                              ?? FilteredRows.FirstOrDefault();
            }
            else
            {
                Preview.Reset("没有找到 DDS 文件");
            }
        }
        catch (OperationCanceledException)
        {
            StatusText = "已取消";
            Log(LogLevel.Warning, "分析已取消");
        }
        catch (Exception ex)
        {
            StatusText = "分析失败";
            Log(LogLevel.Error, $"分析失败: {ex.Message}");
            AppLog.Write("分析失败", ex);
            await _dialogs.ShowMessageAsync("分析失败", ex.Message);
        }
        finally
        {
            IsBusy = false;
            _cancellation?.Dispose();
            _cancellation = null;
        }
    }

    [RelayCommand]
    private async Task ExportCsvAsync()
    {
        if (AllRows.Count == 0)
        {
            return;
        }

        var suggestedName = string.IsNullOrWhiteSpace(FolderPath) ? "manifest.csv" : "manifest.csv";
        var path = await _dialogs.PickSaveFileAsync("导出 CSV", suggestedName, DialogService.CsvFiles);
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            DdsCsvWriter.Write(path, AllRows.Select(row => row.Record));
            _lastCsvPath = path;
            LastCsvPathText = $"已导出 {path}";
            OnPropertyChanged(nameof(HasCsv));
            Log(LogLevel.Success, $"CSV 已导出: {path}");
            StatusText = "CSV 导出完成";
        }
        catch (Exception ex)
        {
            Log(LogLevel.Error, $"导出 CSV 失败: {ex.Message}");
            AppLog.Write("导出 CSV 失败", ex);
            await _dialogs.ShowMessageAsync("导出失败", ex.Message);
        }
    }

    [RelayCommand]
    private void RevealCsv()
    {
        if (!string.IsNullOrWhiteSpace(_lastCsvPath) && File.Exists(_lastCsvPath))
        {
            _dialogs.RevealFile(_lastCsvPath);
        }
    }

    [RelayCommand]
    private void ClearResults()
    {
        AllRows.Clear();
        FilteredRows.Clear();
        EncodingSummary.Clear();
        SelectedRow = null;
        TotalCount = 0;
        SuccessCount = 0;
        ErrorCount = 0;
        EncodingCount = 0;
        HasResults = false;
        _lastCsvPath = null;
        LastCsvPathText = "";
        OnPropertyChanged(nameof(HasCsv));
        RefreshFilter();
        Preview.Reset();
    }

    public override Task HandleDropAsync(IReadOnlyList<string> paths)
    {
        var folder = paths.FirstOrDefault(Directory.Exists);
        if (!string.IsNullOrWhiteSpace(folder))
        {
            FolderPath = folder;
            return Task.CompletedTask;
        }

        var ddsFile = paths.FirstOrDefault(path =>
            File.Exists(path) && path.EndsWith(".dds", StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(ddsFile))
        {
            FolderPath = Path.GetDirectoryName(ddsFile) ?? "";
            return Task.CompletedTask;
        }

        Log(LogLevel.Warning, "请拖放文件夹或 .dds 文件");
        return Task.CompletedTask;
    }

    public override void OnNavigatedTo()
    {
        if (!HasResults)
        {
            Preview.Reset("分析完成后选择文件以预览");
        }
    }

    /// <summary>Starts an analysis run, used by command-line startup.</summary>
    public async Task AnalyzeInitialAsync(string folder)
    {
        FolderPath = folder;
        await StartAnalyzeAsync();
    }

    partial void OnFolderPathChanged(string value)
    {
        OnPropertyChanged(nameof(CanAnalyze));
    }

    partial void OnFilterTextChanged(string value)
    {
        RefreshFilter();
    }

    partial void OnSelectedRowChanged(AnalysisRowItem? value)
    {
        if (_isRefreshingFilter)
        {
            // The list box drops and restores its selection while the filtered
            // collection is rebuilt; the preview is handled once the filter is applied.
            return;
        }

        if (value is null)
        {
            Preview.Reset("选择分析结果中的文件以预览");
            return;
        }

        if (value.IsError)
        {
            Preview.Reset(value.Record.Error ?? "此文件无法解析");
            return;
        }

        _ = Preview.LoadFileAsync(value.FullPath);
    }

    partial void OnIsListEmptyChanged(bool value)
    {
        // Only here to make the generated property observable to the view.
    }

    protected override void OnBusyStateChanged()
    {
        OnPropertyChanged(nameof(CanAnalyze));
        OnPropertyChanged(nameof(CanCancel));
        OnPropertyChanged(nameof(CanExport));
    }

    private void RefreshFilter()
    {
        var previous = SelectedRow;
        var filter = FilterText.Trim();
        var keepsSelection = false;

        _isRefreshingFilter = true;
        try
        {
            FilteredRows.Clear();

            foreach (var row in AllRows)
            {
                if (string.IsNullOrEmpty(filter) || row.SearchText.Contains(filter, StringComparison.OrdinalIgnoreCase))
                {
                    FilteredRows.Add(row);
                }
            }

            keepsSelection = previous is not null && FilteredRows.Contains(previous);
            if (keepsSelection)
            {
                SelectedRow = previous;
            }
        }
        finally
        {
            _isRefreshingFilter = false;
        }

        CountText = $"显示 {FilteredRows.Count} / {AllRows.Count}";
        IsListEmpty = FilteredRows.Count == 0;
        EmptyMessage = AllRows.Count == 0
            ? "选择包含 .dds 文件的文件夹开始分析"
            : "没有符合筛选条件的文件";
        OnPropertyChanged(nameof(CanExport));

        // The selected row was filtered out: drop the selection and its preview.
        if (previous is not null && !keepsSelection)
        {
            SelectedRow = null;
            Preview.Reset("选择分析结果中的文件以预览");
        }
    }
}
