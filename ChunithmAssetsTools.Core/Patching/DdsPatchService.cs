using ChunithmAssetsTools.Core.Dds;

namespace ChunithmAssetsTools.Core.Patching;

/// <summary>Patches modified DDS textures back into .afb / .svo containers.</summary>
public sealed class DdsPatchService
{
    /// <summary>Scans a container and returns its embedded DDS entries.</summary>
    public IReadOnlyList<EmbeddedDdsEntry> GetEntries(string sourceFile)
    {
        if (!File.Exists(sourceFile))
        {
            throw new DdsPatchValidationException(DdsPatchErrorKind.FileNotFound, $"源文件不存在: {sourceFile}");
        }

        if (!EmbeddedDdsScanner.IsContainerFile(sourceFile))
        {
            throw new DdsPatchValidationException(
                DdsPatchErrorKind.UnsupportedFile,
                $"不支持的文件类型: {Path.GetExtension(sourceFile)}（仅支持 .afb / .svo）");
        }

        return EmbeddedDdsScanner.ScanFile(sourceFile);
    }

    /// <summary>Validates a patch request without writing anything.</summary>
    public DdsPatchPlan CreatePlan(string sourceFile, string modifiedDdsFile, int index)
    {
        if (string.IsNullOrWhiteSpace(sourceFile) || !File.Exists(sourceFile))
        {
            return Fail(sourceFile, modifiedDdsFile, index, DdsPatchErrorKind.FileNotFound, $"源文件不存在: {sourceFile}");
        }

        if (!EmbeddedDdsScanner.IsContainerFile(sourceFile))
        {
            return Fail(
                sourceFile,
                modifiedDdsFile,
                index,
                DdsPatchErrorKind.UnsupportedFile,
                $"不支持的文件类型: {Path.GetExtension(sourceFile)}（仅支持 .afb / .svo）");
        }

        if (index < 1)
        {
            return Fail(sourceFile, modifiedDdsFile, index, DdsPatchErrorKind.IndexOutOfRange, "DDS 序号必须是大于 0 的整数");
        }

        byte[] sourceData;
        try
        {
            sourceData = File.ReadAllBytes(sourceFile);
        }
        catch (Exception ex)
        {
            return Fail(sourceFile, modifiedDdsFile, index, DdsPatchErrorKind.FileNotFound, $"无法读取源文件: {ex.Message}");
        }

        var entries = EmbeddedDdsScanner.Scan(sourceData, EmbeddedDdsScanner.IsAfbFile(sourceFile));
        if (entries.Count == 0)
        {
            return Fail(
                sourceFile,
                modifiedDdsFile,
                index,
                DdsPatchErrorKind.NoEmbeddedDds,
                "源文件中没有找到内嵌的 DDS 纹理",
                entries);
        }

        if (index > entries.Count)
        {
            return Fail(
                sourceFile,
                modifiedDdsFile,
                index,
                DdsPatchErrorKind.IndexOutOfRange,
                $"源文件中只包含 {entries.Count} 个 DDS 文件，无法访问第 {index} 个",
                entries);
        }

        var target = entries[index - 1];

        if (string.IsNullOrWhiteSpace(modifiedDdsFile) || !File.Exists(modifiedDdsFile))
        {
            return Fail(
                sourceFile,
                modifiedDdsFile,
                index,
                DdsPatchErrorKind.FileNotFound,
                $"修改后的 DDS 文件不存在: {modifiedDdsFile}",
                entries,
                target);
        }

        long newLength;
        try
        {
            newLength = new FileInfo(modifiedDdsFile).Length;
            DdsFileMetadata.ParseFile(modifiedDdsFile);
        }
        catch (Exception ex)
        {
            return Fail(
                sourceFile,
                modifiedDdsFile,
                index,
                DdsPatchErrorKind.InvalidDds,
                $"修改的 DDS 文件无效: {ex.Message}",
                entries,
                target);
        }

        if (newLength > target.Length)
        {
            return Fail(
                sourceFile,
                modifiedDdsFile,
                index,
                DdsPatchErrorKind.DdsTooLarge,
                $"新 DDS ({newLength} 字节) 比原 DDS ({target.Length} 字节) 大，无法修补",
                entries,
                target,
                (int)newLength);
        }

        return new DdsPatchPlan
        {
            SourceFile = sourceFile,
            ModifiedDdsFile = modifiedDdsFile,
            Index = index,
            Entries = entries,
            Target = target,
            NewLength = (int)newLength,
        };
    }

    /// <summary>
    /// Applies a previously validated plan. The source file is modified in
    /// place; a backup is created by default.
    /// </summary>
    public DdsPatchResult Patch(DdsPatchPlan plan, DdsPatchOptions options)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(options);

        if (!plan.CanApply)
        {
            throw new DdsPatchValidationException(
                plan.ErrorKind == DdsPatchErrorKind.None ? DdsPatchErrorKind.InvalidDds : plan.ErrorKind,
                plan.Error ?? "修补计划无效");
        }

        if (plan.RequiresForce && !options.ForceShrink)
        {
            throw new DdsPatchSizeMismatchException(
                plan.Index,
                plan.Target!.Offset,
                plan.Target.Length,
                plan.NewLength);
        }

        // Re-read both files so the patch reflects their current state.
        var sourceData = File.ReadAllBytes(plan.SourceFile);
        var ddsData = File.ReadAllBytes(plan.ModifiedDdsFile);

        if (ddsData.Length < 4 || !DdsConstants.HasMagic(ddsData))
        {
            throw new DdsPatchValidationException(DdsPatchErrorKind.InvalidDds, "修改的 DDS 文件没有有效的 DDS 头");
        }

        var entries = EmbeddedDdsScanner.Scan(sourceData, EmbeddedDdsScanner.IsAfbFile(plan.SourceFile));
        var target = entries.ElementAtOrDefault(plan.Index - 1)
            ?? throw new DdsPatchValidationException(
                DdsPatchErrorKind.IndexOutOfRange,
                $"源文件中只包含 {entries.Count} 个 DDS 文件，无法访问第 {plan.Index} 个");

        if (ddsData.Length > target.Length)
        {
            throw new DdsPatchValidationException(
                DdsPatchErrorKind.DdsTooLarge,
                $"新 DDS ({ddsData.Length} 字节) 比原 DDS ({target.Length} 字节) 大，无法修补");
        }

        if (ddsData.Length < target.Length && !options.ForceShrink)
        {
            throw new DdsPatchSizeMismatchException(
                plan.Index,
                target.Offset,
                target.Length,
                ddsData.Length);
        }

        string? backupPath = null;
        var backupCreated = false;
        if (options.CreateBackup)
        {
            backupPath = plan.SourceFile + ".bak";
            if (!File.Exists(backupPath))
            {
                File.Copy(plan.SourceFile, backupPath);
                backupCreated = true;
            }
        }

        Buffer.BlockCopy(ddsData, 0, sourceData, target.Offset, ddsData.Length);
        File.WriteAllBytes(plan.SourceFile, sourceData);

        return new DdsPatchResult
        {
            SourceFile = plan.SourceFile,
            Index = plan.Index,
            Offset = target.Offset,
            OldLength = target.Length,
            NewLength = ddsData.Length,
            BackupPath = backupPath,
            BackupCreated = backupCreated,
        };
    }

    private static DdsPatchPlan Fail(
        string sourceFile,
        string modifiedDdsFile,
        int index,
        DdsPatchErrorKind kind,
        string message,
        IReadOnlyList<EmbeddedDdsEntry>? entries = null,
        EmbeddedDdsEntry? target = null,
        int newLength = 0)
    {
        return new DdsPatchPlan
        {
            SourceFile = sourceFile,
            ModifiedDdsFile = modifiedDdsFile,
            Index = index,
            Entries = entries ?? [],
            Target = target,
            NewLength = newLength,
            ErrorKind = kind,
            Error = message,
        };
    }
}
