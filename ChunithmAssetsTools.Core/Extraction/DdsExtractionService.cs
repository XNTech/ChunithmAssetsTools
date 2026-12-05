using ChunithmAssetsTools.Core.Dds;

namespace ChunithmAssetsTools.Core.Extraction;

/// <summary>Extracts embedded DDS textures from .afb / .svo files.</summary>
public sealed class DdsExtractionService
{
    /// <summary>Runs an extraction. The method is synchronous; callers should run it on a worker thread.</summary>
    public DdsExtractionResult Extract(
        IEnumerable<string> sources,
        DdsExtractionOptions options,
        IProgress<DdsExtractionProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(options);

        var result = new DdsExtractionResult();
        var sourceFiles = CollectSourceFiles(sources, options.Recursive, result, cancellationToken);

        if (sourceFiles.Count == 0)
        {
            progress?.Report(new DdsExtractionProgress(0, 0, null, 0, 0, 0, "没有找到可处理的 .afb / .svo 文件"));
            return result;
        }

        progress?.Report(new DdsExtractionProgress(0, sourceFiles.Count, null, 0, 0, 0, $"找到 {sourceFiles.Count} 个文件"));

        var writtenPaths = new HashSet<string>(PathComparer);
        for (var fileIndex = 0; fileIndex < sourceFiles.Count; fileIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sourceFile = sourceFiles[fileIndex];
            var fileResult = new DdsExtractionFileResult { SourceFile = sourceFile };
            result.Files.Add(fileResult);

            var baseProgress = fileIndex;
            progress?.Report(new DdsExtractionProgress(
                baseProgress,
                sourceFiles.Count,
                sourceFile,
                0,
                0,
                Percent(baseProgress, sourceFiles.Count, 0, 0),
                $"正在读取 {Path.GetFileName(sourceFile)}"));

            try
            {
                var fileData = File.ReadAllBytes(sourceFile);
                var entries = EmbeddedDdsScanner.Scan(fileData, EmbeddedDdsScanner.IsAfbFile(sourceFile));
                fileResult.DdsCount = entries.Count;

                if (entries.Count == 0)
                {
                    fileResult.Warnings.Add("未找到内嵌的 DDS 纹理");
                }
                else
                {
                    var outputDirectory = ResolveOutputDirectory(sourceFile, options);
                    fileResult.OutputDirectory = outputDirectory;
                    Directory.CreateDirectory(outputDirectory);

                    var baseName = Path.GetFileNameWithoutExtension(sourceFile);
                    for (var entryIndex = 0; entryIndex < entries.Count; entryIndex++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var entry = entries[entryIndex];
                        var outputPath = Path.Combine(outputDirectory, $"{baseName}_{entry.Index}.dds");

                        if (!options.OverwriteExisting && File.Exists(outputPath))
                        {
                            fileResult.SkippedCount++;
                            fileResult.Warnings.Add($"已跳过已存在的文件: {Path.GetFileName(outputPath)}");
                        }
                        else
                        {
                            var payload = entry.CopyFrom(fileData);
                            File.WriteAllBytes(outputPath, payload);
                            if (!writtenPaths.Add(Path.GetFullPath(outputPath)))
                            {
                                fileResult.Warnings.Add($"输出文件与本次运行中的其他源文件冲突，已覆盖: {Path.GetFileName(outputPath)}");
                            }

                            fileResult.Extracted.Add(new ExtractedDdsFile(
                                sourceFile,
                                outputPath,
                                entry.Index,
                                entry.Length,
                                entry.Metadata));
                        }

                        progress?.Report(new DdsExtractionProgress(
                            baseProgress,
                            sourceFiles.Count,
                            sourceFile,
                            entryIndex + 1,
                            entries.Count,
                            Percent(baseProgress, sourceFiles.Count, entryIndex + 1, entries.Count),
                            $"已保存 {Path.GetFileName(outputPath)}"));
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                fileResult.Error = ex.Message;
            }

            progress?.Report(new DdsExtractionProgress(
                fileIndex + 1,
                sourceFiles.Count,
                sourceFile,
                fileResult.Extracted.Count,
                fileResult.DdsCount,
                Percent(fileIndex + 1, sourceFiles.Count, 0, 0),
                fileResult.Success
                    ? $"完成 {Path.GetFileName(sourceFile)}"
                    : $"处理失败 {Path.GetFileName(sourceFile)}: {fileResult.Error}"));
        }

        progress?.Report(new DdsExtractionProgress(
            sourceFiles.Count,
            sourceFiles.Count,
            null,
            0,
            0,
            100,
            $"提取完成，共 {result.TotalDds} 个 DDS"));

        return result;
    }

    private static List<string> CollectSourceFiles(
        IEnumerable<string> sources,
        bool recursive,
        DdsExtractionResult result,
        CancellationToken cancellationToken)
    {
        var files = new List<string>();
        var seen = new HashSet<string>(PathComparer);

        foreach (var source in sources)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(source))
            {
                continue;
            }

            var trimmed = source.Trim().Trim('"');
            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(trimmed);
            }
            catch (Exception ex)
            {
                result.InputErrors.Add($"无效路径: {trimmed} ({ex.Message})");
                continue;
            }

            if (File.Exists(fullPath))
            {
                if (!EmbeddedDdsScanner.IsContainerFile(fullPath))
                {
                    result.InputErrors.Add($"不支持的文件类型: {fullPath}（仅支持 .afb / .svo）");
                }
                else if (seen.Add(fullPath))
                {
                    files.Add(fullPath);
                }

                continue;
            }

            if (Directory.Exists(fullPath))
            {
                try
                {
                    var enumerationOptions = new EnumerationOptions
                    {
                        RecurseSubdirectories = recursive,
                        IgnoreInaccessible = true,
                        ReturnSpecialDirectories = false,
                    };

                    var discovered = Directory.EnumerateFiles(fullPath, "*", enumerationOptions)
                        .Where(EmbeddedDdsScanner.IsContainerFile)
                        .OrderBy(path => path, PathComparer);

                    foreach (var file in discovered)
                    {
                        if (seen.Add(file))
                        {
                            files.Add(file);
                        }
                    }
                }
                catch (Exception ex)
                {
                    result.InputErrors.Add($"无法读取文件夹: {fullPath} ({ex.Message})");
                }

                continue;
            }

            result.InputErrors.Add($"路径不存在: {fullPath}");
        }

        files.Sort(PathComparer);
        return files;
    }

    private static string ResolveOutputDirectory(string sourceFile, DdsExtractionOptions options)
    {
        var baseName = Path.GetFileNameWithoutExtension(sourceFile);
        var sourceDirectory = Path.GetDirectoryName(sourceFile) ?? Directory.GetCurrentDirectory();

        if (string.IsNullOrWhiteSpace(options.OutputDirectory))
        {
            return Path.Combine(sourceDirectory, $"{baseName}_extracted");
        }

        var outputRoot = Path.GetFullPath(options.OutputDirectory);
        return options.FlattenOutput
            ? outputRoot
            : Path.Combine(outputRoot, $"{baseName}_extracted");
    }

    private static double Percent(int completedFiles, int totalFiles, int completedDds, int totalDds)
    {
        if (totalFiles <= 0)
        {
            return 0;
        }

        var fileFraction = totalDds > 0 ? (double)completedDds / totalDds : 0;
        var value = (completedFiles + fileFraction) / totalFiles * 100;
        return Math.Clamp(value, 0, 100);
    }

    private static StringComparer PathComparer =>
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
}
