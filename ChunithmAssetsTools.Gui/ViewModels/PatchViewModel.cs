using System.Collections.ObjectModel;
using ChunithmAssetsTools.Core.Analysis;
using ChunithmAssetsTools.Core.Dds;
using ChunithmAssetsTools.Core.Patching;
using ChunithmAssetsTools.Gui.Models;
using ChunithmAssetsTools.Gui.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChunithmAssetsTools.Gui.ViewModels;

public partial class PatchViewModel : PageViewModelBase
{
    private readonly DialogService _dialogs;
    private readonly DdsPatchService _service = new();
    private byte[]? _sourceBytes;

    public PatchViewModel(DialogService dialogs)
    {
        _dialogs = dialogs;
    }

    public override string Title => "修补 DDS";

    public override string Subtitle => "把修改后的 DDS 重新写回 .afb / .svo，自动校验大小并创建备份";

    public ObservableCollection<DdsEntryItem> Entries { get; } = [];

    [ObservableProperty]
    private string _sourcePath = "";

    [ObservableProperty]
    private string _modifiedDdsPath = "";

    [ObservableProperty]
    private DdsEntryItem? _selectedEntry;

    [ObservableProperty]
    private bool _createBackup = true;

    [ObservableProperty]
    private bool _forceShrink;

    [ObservableProperty]
    private string _sourceSummary = "尚未加载源文件";

    [ObservableProperty]
    private string _targetSummary = "请选择要替换的 DDS";

    [ObservableProperty]
    private string _modifiedInfo = "-";

    [ObservableProperty]
    private string _comparisonText = "选择修改后的 DDS 以比较大小";

    [ObservableProperty]
    private bool _comparisonIsError;

    [ObservableProperty]
    private bool _comparisonIsWarning;

    [ObservableProperty]
    private bool _hasSource;

    [ObservableProperty]
    private bool _hasBackup;

    [ObservableProperty]
    private string _backupPath = "";

    [ObservableProperty]
    private int _entryCount;

    public bool HasEntries => Entries.Count > 0;

    public bool CanLoad => !IsBusy && !string.IsNullOrWhiteSpace(SourcePath) && File.Exists(SourcePath);

    public bool CanPatch =>
        !IsBusy
        && SelectedEntry is not null
        && !string.IsNullOrWhiteSpace(ModifiedDdsPath)
        && File.Exists(ModifiedDdsPath)
        && !ComparisonIsError;

    public bool CanRestore => !IsBusy && HasBackup && !string.IsNullOrWhiteSpace(SourcePath) && File.Exists(SourcePath + ".bak");

    public bool ComparisonIsNeutral => !ComparisonIsError && !ComparisonIsWarning;

    public bool CanOpenSourceFolder => !string.IsNullOrWhiteSpace(SourcePath) && Directory.Exists(Path.GetDirectoryName(SourcePath));

    [RelayCommand]
    private async Task BrowseSourceAsync()
    {
        var paths = await _dialogs.PickFilesAsync("选择 .afb / .svo 文件", DialogService.AfbSvoFiles, allowMultiple: false);
        var path = paths.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        SourcePath = path;
        await LoadSourceAsync();
    }

    [RelayCommand]
    private async Task BrowseModifiedDdsAsync()
    {
        var paths = await _dialogs.PickFilesAsync("选择修改后的 DDS", DialogService.DdsFiles, allowMultiple: false);
        var path = paths.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(path))
        {
            ModifiedDdsPath = path;
            UpdateComparison();
        }
    }

    [RelayCommand]
    private async Task LoadSourceAsync()
    {
        if (!CanLoad)
        {
            if (!File.Exists(SourcePath))
            {
                Log(LogLevel.Warning, "请先选择一个存在的 .afb / .svo 文件");
            }

            return;
        }

        IsBusy = true;
        StatusText = "正在加载源文件...";
        try
        {
            await LoadSourceCoreAsync(null);
            StatusText = $"已加载 {Entries.Count} 个内嵌 DDS";
            Log(LogLevel.Success, $"已加载 {Path.GetFileName(SourcePath)}，共 {Entries.Count} 个 DDS");
        }
        catch (Exception ex)
        {
            StatusText = "加载失败";
            Log(LogLevel.Error, $"加载失败: {ex.Message}");
            AppLog.Write("加载源文件失败", ex);
            await _dialogs.ShowMessageAsync("加载失败", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task PatchAsync()
    {
        if (!CanPatch || SelectedEntry is null)
        {
            return;
        }

        var index = SelectedEntry.Index;
        IsBusy = true;
        StatusText = "正在校验修补计划...";
        try
        {
            var sourcePath = SourcePath;
            var modifiedPath = ModifiedDdsPath;
            var plan = await Task.Run(() => _service.CreatePlan(sourcePath, modifiedPath, index));

            if (!plan.CanApply)
            {
                StatusText = "无法修补";
                Log(LogLevel.Error, plan.Error ?? "修补计划无效");
                await _dialogs.ShowMessageAsync("无法修补", plan.Error ?? "修补计划无效");
                return;
            }

            var force = ForceShrink;
            if (plan.RequiresForce && !force)
            {
                var message =
                    $"新的 DDS 比原文件中的第 {index} 个 DDS 小 {plan.PreservedBytes} 字节。\n\n" +
                    $"原 DDS：{plan.Target!.Length} 字节\n" +
                    $"新 DDS：{plan.NewLength} 字节\n" +
                    $"原文件偏移：{plan.Target.OffsetText}\n\n" +
                    "继续将只覆盖前面的新数据，并保留原 DDS 尾部字节。强制修补可能破坏纹理结构，是否继续？";

                var confirmed = await _dialogs.ConfirmAsync(
                    "确认缩小修补",
                    message,
                    "继续修补",
                    "取消",
                    danger: true,
                    warning: true);

                if (!confirmed)
                {
                    StatusText = "已取消修补";
                    Log(LogLevel.Warning, "用户取消了缩小修补");
                    return;
                }

                force = true;
            }

            StatusText = "正在写入源文件...";
            var options = new DdsPatchOptions
            {
                ForceShrink = force,
                CreateBackup = CreateBackup,
            };

            var result = await Task.Run(() => _service.Patch(plan, options));

            StatusText = "修补完成";
            Log(
                LogLevel.Success,
                $"已将第 {result.Index} 个 DDS 写回 {Path.GetFileName(result.SourceFile)}（{result.OldLength} → {result.NewLength} 字节，偏移 {plan.Target!.OffsetText}）");

            if (result.Shrink)
            {
                Log(LogLevel.Warning, $"缩小修补：保留了原 DDS 尾部 {result.PreservedBytes} 字节");
            }

            if (result.BackupCreated && !string.IsNullOrWhiteSpace(result.BackupPath))
            {
                Log(LogLevel.Success, $"已创建备份: {result.BackupPath}");
            }
            else if (!string.IsNullOrWhiteSpace(result.BackupPath))
            {
                Log(LogLevel.Info, $"使用已有备份: {result.BackupPath}");
            }

            HasBackup = File.Exists(SourcePath + ".bak");
            BackupPath = SourcePath + ".bak";
            await LoadSourceCoreAsync(result.Index);

            var details = $"第 {result.Index} 个 DDS 已成功写回。\n\n" +
                          $"文件：{Path.GetFileName(result.SourceFile)}\n" +
                          $"偏移：0x{result.Offset:X8}\n" +
                          $"大小：{result.OldLength} → {result.NewLength} 字节\n" +
                          (result.BackupPath is not null ? $"备份：{result.BackupPath}" : "未创建备份");
            await _dialogs.ShowMessageAsync("修补完成", details);
        }
        catch (DdsPatchSizeMismatchException ex)
        {
            StatusText = "需要确认缩小修补";
            Log(LogLevel.Warning, ex.Message);
            await _dialogs.ShowMessageAsync("DDS 大小不匹配", ex.Message);
        }
        catch (DdsPatchException ex)
        {
            StatusText = "修补失败";
            Log(LogLevel.Error, ex.Message);
            await _dialogs.ShowMessageAsync("修补失败", ex.Message);
        }
        catch (Exception ex)
        {
            StatusText = "修补失败";
            Log(LogLevel.Error, $"修补失败: {ex.Message}");
            AppLog.Write("修补失败", ex);
            await _dialogs.ShowMessageAsync("修补失败", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RestoreBackupAsync()
    {
        if (!CanRestore)
        {
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            "从备份恢复",
            $"将使用备份覆盖当前源文件：\n\n{SourcePath}.bak\n\n当前文件中的修改将会丢失，是否继续？",
            "恢复备份",
            "取消",
            danger: true,
            warning: true);

        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        StatusText = "正在恢复备份...";
        try
        {
            await Task.Run(() => File.Copy(SourcePath + ".bak", SourcePath, overwrite: true));
            Log(LogLevel.Success, $"已从备份恢复 {Path.GetFileName(SourcePath)}");
            var index = SelectedEntry?.Index;
            await LoadSourceCoreAsync(index);
            StatusText = "已恢复备份";
        }
        catch (Exception ex)
        {
            StatusText = "恢复失败";
            Log(LogLevel.Error, $"恢复失败: {ex.Message}");
            AppLog.Write("恢复备份失败", ex);
            await _dialogs.ShowMessageAsync("恢复失败", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void OpenSourceFolder()
    {
        var directory = Path.GetDirectoryName(SourcePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            _dialogs.OpenDirectory(directory);
        }
    }

    public override async Task HandleDropAsync(IReadOnlyList<string> paths)
    {
        var container = paths.FirstOrDefault(path =>
            File.Exists(path)
            && (path.EndsWith(".afb", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".svo", StringComparison.OrdinalIgnoreCase)));

        var dds = paths.FirstOrDefault(path =>
            File.Exists(path) && path.EndsWith(".dds", StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(container))
        {
            SourcePath = container;
            await LoadSourceAsync();
        }

        if (!string.IsNullOrWhiteSpace(dds))
        {
            ModifiedDdsPath = dds;
            UpdateComparison();
        }

        if (string.IsNullOrWhiteSpace(container) && string.IsNullOrWhiteSpace(dds))
        {
            Log(LogLevel.Warning, "请拖放 .afb / .svo 文件以及可选的 .dds 文件");
        }
    }

    public override void OnNavigatedTo()
    {
        if (!HasSource)
        {
            Preview.Reset("加载 .afb / .svo 后，选择内嵌的 DDS 以预览");
        }
    }

    /// <summary>Loads a source container plus a modified DDS, used by command-line startup.</summary>
    public async Task LoadInitialAsync(string sourcePath, string modifiedDdsPath)
    {
        SourcePath = sourcePath;
        ModifiedDdsPath = modifiedDdsPath;
        if (CanLoad)
        {
            await LoadSourceAsync();
        }

        if (Entries.Count > 0 && File.Exists(modifiedDdsPath))
        {
            try
            {
                var length = new FileInfo(modifiedDdsPath).Length;
                var metadata = DdsFileMetadata.ParseFile(modifiedDdsPath);
                var match = Entries.FirstOrDefault(entry => entry.Entry.Length == length)
                            ?? Entries.FirstOrDefault(entry =>
                                string.Equals(entry.Format, metadata.Encoding, StringComparison.OrdinalIgnoreCase))
                            ?? Entries[0];
                SelectedEntry = match;
            }
            catch
            {
                // Keep the default selection when the modified file cannot be inspected.
            }
        }

        UpdateComparison();
    }

    partial void OnSourcePathChanged(string value)
    {
        OnPropertyChanged(nameof(CanLoad));
        OnPropertyChanged(nameof(CanOpenSourceFolder));
        OnPropertyChanged(nameof(CanRestore));
    }

    partial void OnModifiedDdsPathChanged(string value)
    {
        UpdateComparison();
    }

    partial void OnSelectedEntryChanged(DdsEntryItem? value)
    {
        if (value is null)
        {
            TargetSummary = "请选择要替换的 DDS";
            Preview.Reset("请选择一个内嵌的 DDS");
            UpdateComparison();
            return;
        }

        TargetSummary = $"第 {value.Index} 个 DDS · {value.Format} · {value.Resolution} · {value.LengthText} · 偏移 {value.OffsetText}";

        if (_sourceBytes is not null && value.HasMetadata)
        {
            var payload = value.Entry.CopyFrom(_sourceBytes);
            _ = Preview.LoadBytesAsync(
                payload,
                $"{Path.GetFileName(SourcePath)} · #{value.Index}",
                $"{SourcePath} (offset {value.OffsetText})");
        }
        else
        {
            Preview.Reset("此 DDS 头无法解析，无法预览");
        }

        UpdateComparison();
    }

    partial void OnComparisonIsErrorChanged(bool value)
    {
        OnPropertyChanged(nameof(CanPatch));
        OnPropertyChanged(nameof(ComparisonIsNeutral));
    }

    partial void OnComparisonIsWarningChanged(bool value)
    {
        OnPropertyChanged(nameof(ComparisonIsNeutral));
    }

    partial void OnHasBackupChanged(bool value)
    {
        OnPropertyChanged(nameof(CanRestore));
    }

    partial void OnForceShrinkChanged(bool value)
    {
        UpdateComparison();
    }

    protected override void OnBusyStateChanged()
    {
        OnPropertyChanged(nameof(CanLoad));
        OnPropertyChanged(nameof(CanPatch));
        OnPropertyChanged(nameof(CanRestore));
    }

    private async Task LoadSourceCoreAsync(int? selectIndex)
    {
        var sourcePath = SourcePath;
        var data = await Task.Run(() => File.ReadAllBytes(sourcePath));
        var entries = await Task.Run(() => EmbeddedDdsScanner.Scan(
            data,
            sourcePath.EndsWith(".afb", StringComparison.OrdinalIgnoreCase)));

        _sourceBytes = data;
        Entries.Clear();
        foreach (var entry in entries)
        {
            Entries.Add(new DdsEntryItem(sourcePath, entry));
        }

        HasSource = Entries.Count > 0;
        EntryCount = Entries.Count;
        HasBackup = File.Exists(sourcePath + ".bak");
        BackupPath = sourcePath + ".bak";
        SourceSummary = $"{Path.GetFileName(sourcePath)} · {DdsByteSize.Format(new FileInfo(sourcePath).Length)} · {Entries.Count} 个内嵌 DDS";

        if (Entries.Count == 0)
        {
            SelectedEntry = null;
            Preview.Reset("源文件中没有找到内嵌的 DDS");
            Log(LogLevel.Warning, "源文件中没有找到内嵌的 DDS");
        }
        else
        {
            var targetIndex = selectIndex ?? SelectedEntry?.Index ?? 1;
            SelectedEntry = Entries[Math.Clamp(targetIndex - 1, 0, Entries.Count - 1)];
            Log(LogLevel.Info, $"扫描到 {Entries.Count} 个内嵌 DDS");
        }
    }

    private void UpdateComparison()
    {
        ComparisonIsError = false;
        ComparisonIsWarning = false;

        if (SelectedEntry is null)
        {
            ComparisonText = "请先选择一个内嵌的 DDS";
            ModifiedInfo = "-";
            OnPropertyChanged(nameof(CanPatch));
            return;
        }

        if (string.IsNullOrWhiteSpace(ModifiedDdsPath))
        {
            ComparisonText = "选择修改后的 DDS 以比较大小";
            ModifiedInfo = "-";
            OnPropertyChanged(nameof(CanPatch));
            return;
        }

        if (!File.Exists(ModifiedDdsPath))
        {
            ComparisonText = "修改后的 DDS 文件不存在";
            ModifiedInfo = "-";
            ComparisonIsError = true;
            OnPropertyChanged(nameof(CanPatch));
            return;
        }

        try
        {
            var fileInfo = new FileInfo(ModifiedDdsPath);
            var metadata = DdsFileMetadata.ParseFile(ModifiedDdsPath);
            var newLength = fileInfo.Length;
            var oldLength = SelectedEntry.Entry.Length;
            ModifiedInfo = $"{metadata.Resolution} · {metadata.Encoding} · {DdsByteSize.Format(newLength)}";

            if (newLength > oldLength)
            {
                ComparisonText = $"新 DDS 比原 DDS 大 {DdsByteSize.Format(newLength - oldLength)}，无法修补";
                ComparisonIsError = true;
            }
            else if (newLength == oldLength)
            {
                ComparisonText = $"大小一致（{DdsByteSize.Format(newLength)}），可以安全修补";
            }
            else
            {
                var preserved = oldLength - newLength;
                ComparisonText = ForceShrink
                    ? $"已允许缩小：新 DDS 小 {DdsByteSize.Format(preserved)}，将保留原尾部字节"
                    : $"新 DDS 小 {DdsByteSize.Format(preserved)}，修补时会要求确认";
                ComparisonIsWarning = true;
            }
        }
        catch (Exception ex)
        {
            ComparisonText = $"无法读取修改后的 DDS：{ex.Message}";
            ModifiedInfo = "-";
            ComparisonIsError = true;
        }

        OnPropertyChanged(nameof(CanPatch));
    }
}
