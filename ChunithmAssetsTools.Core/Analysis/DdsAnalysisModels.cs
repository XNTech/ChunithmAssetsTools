using ChunithmAssetsTools.Core.Dds;

namespace ChunithmAssetsTools.Core.Analysis;

/// <summary>Progress information for a DDS analysis run.</summary>
public readonly record struct DdsAnalysisProgress(
    int Current,
    int Total,
    string? CurrentFile,
    double Percent,
    string Message);

/// <summary>One row in the analysis output.</summary>
public sealed class DdsAnalysisRecord
{
    public required string FullPath { get; init; }

    public required string RelativePath { get; init; }

    /// <summary>Encoding name, or "错误: ..." for unreadable files (matches the CSV format).</summary>
    public required string Encoding { get; init; }

    public required string Resolution { get; init; }

    public required uint MipmapLevels { get; init; }

    public required long FileSizeBytes { get; init; }

    public bool IsError { get; init; }

    public string? Error { get; init; }

    public string FileSizeText => DdsByteSize.Format(FileSizeBytes);
}

/// <summary>Result of an analysis run.</summary>
public sealed class DdsAnalysisResult
{
    public required string RootDirectory { get; init; }

    public List<DdsAnalysisRecord> Records { get; } = [];

    public int SuccessCount => Records.Count(r => !r.IsError);

    public int ErrorCount => Records.Count(r => r.IsError);

    public int TotalCount => Records.Count;

    public IReadOnlyList<DdsEncodingCount> EncodingSummary =>
        Records.Where(r => !r.IsError)
            .GroupBy(r => r.Encoding, StringComparer.OrdinalIgnoreCase)
            .Select(g => new DdsEncodingCount(g.Key, g.Count()))
            .OrderByDescending(g => g.Count)
            .ThenBy(g => g.Encoding, StringComparer.OrdinalIgnoreCase)
            .ToList();
}

public sealed record DdsEncodingCount(string Encoding, int Count);

/// <summary>Formats byte counts for display.</summary>
public static class DdsByteSize
{
    public static string Format(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:0.#} KB";
        }

        if (bytes < 1024L * 1024 * 1024)
        {
            return $"{bytes / (1024.0 * 1024.0):0.##} MB";
        }

        return $"{bytes / (1024.0 * 1024.0 * 1024.0):0.##} GB";
    }
}
