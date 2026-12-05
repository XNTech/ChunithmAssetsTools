using ChunithmAssetsTools.Core.Dds;

namespace ChunithmAssetsTools.Core.Analysis;

/// <summary>Scans a folder for .dds files and parses their headers.</summary>
public sealed class DdsAnalysisService
{
    public DdsAnalysisResult Analyze(
        string folder,
        bool recursive,
        IProgress<DdsAnalysisProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            throw new ArgumentException("文件夹路径不能为空", nameof(folder));
        }

        var fullFolder = Path.GetFullPath(folder);
        if (!Directory.Exists(fullFolder))
        {
            throw new DirectoryNotFoundException($"文件夹不存在: {fullFolder}");
        }

        var enumerationOptions = new EnumerationOptions
        {
            RecurseSubdirectories = recursive,
            IgnoreInaccessible = true,
            ReturnSpecialDirectories = false,
        };

        var files = Directory.EnumerateFiles(fullFolder, "*", enumerationOptions)
            .Where(path => string.Equals(Path.GetExtension(path), ".dds", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, PathComparer)
            .ToList();

        var result = new DdsAnalysisResult { RootDirectory = fullFolder };
        if (files.Count == 0)
        {
            progress?.Report(new DdsAnalysisProgress(0, 0, null, 0, "未找到任何 DDS 文件"));
            return result;
        }

        progress?.Report(new DdsAnalysisProgress(0, files.Count, null, 0, $"找到 {files.Count} 个 DDS 文件"));

        for (var index = 0; index < files.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var filePath = files[index];
            var relativePath = Path.GetRelativePath(fullFolder, filePath);
            long fileSize = 0;

            try
            {
                fileSize = new FileInfo(filePath).Length;
                var metadata = DdsFileMetadata.ParseFile(filePath);
                result.Records.Add(new DdsAnalysisRecord
                {
                    FullPath = filePath,
                    RelativePath = relativePath,
                    Encoding = metadata.Encoding,
                    Resolution = metadata.Resolution,
                    MipmapLevels = metadata.MipMapCount == 0 ? 1 : metadata.MipMapCount,
                    FileSizeBytes = fileSize,
                });
            }
            catch (Exception ex)
            {
                result.Records.Add(new DdsAnalysisRecord
                {
                    FullPath = filePath,
                    RelativePath = relativePath,
                    Encoding = $"错误: {ex.Message}",
                    Resolution = "N/A",
                    MipmapLevels = 0,
                    FileSizeBytes = fileSize,
                    IsError = true,
                    Error = ex.Message,
                });
            }

            progress?.Report(new DdsAnalysisProgress(
                index + 1,
                files.Count,
                filePath,
                (index + 1) * 100.0 / files.Count,
                $"正在分析 {Path.GetFileName(filePath)}"));
        }

        progress?.Report(new DdsAnalysisProgress(
            files.Count,
            files.Count,
            null,
            100,
            $"分析完成，成功 {result.SuccessCount} 个，失败 {result.ErrorCount} 个"));

        return result;
    }

    private static StringComparer PathComparer =>
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
}
