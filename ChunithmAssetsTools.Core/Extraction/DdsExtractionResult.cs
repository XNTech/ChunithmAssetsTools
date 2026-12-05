using ChunithmAssetsTools.Core.Dds;

namespace ChunithmAssetsTools.Core.Extraction;

/// <summary>One .dds file written by the extractor.</summary>
public sealed record ExtractedDdsFile(
    string SourceFile,
    string OutputPath,
    int Index,
    int Length,
    DdsFileMetadata? Metadata);

/// <summary>Result of processing one .afb / .svo source file.</summary>
public sealed class DdsExtractionFileResult
{
    public required string SourceFile { get; init; }

    public string? OutputDirectory { get; set; }

    public int DdsCount { get; set; }

    public int SkippedCount { get; set; }

    public List<ExtractedDdsFile> Extracted { get; } = [];

    public List<string> Warnings { get; } = [];

    public string? Error { get; set; }

    public bool Success => Error is null;

    public string FileName => Path.GetFileName(SourceFile);
}

/// <summary>Result of an extraction run.</summary>
public sealed class DdsExtractionResult
{
    public List<DdsExtractionFileResult> Files { get; } = [];

    /// <summary>Problems with the source paths themselves (missing/unsupported).</summary>
    public List<string> InputErrors { get; } = [];

    public IEnumerable<ExtractedDdsFile> ExtractedFiles => Files.SelectMany(f => f.Extracted);

    public int TotalFiles => Files.Count;

    public int SuccessfulFiles => Files.Count(f => f.Success);

    public int FailedFiles => Files.Count(f => !f.Success);

    public int TotalDds => Files.Sum(f => f.DdsCount);

    public int SkippedFiles => Files.Sum(f => f.SkippedCount);

    public long TotalBytes => ExtractedFiles.Sum(f => (long)f.Length);

    public IEnumerable<string> OutputDirectories =>
        Files.Select(f => f.OutputDirectory)
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(d => d!)
            .Distinct(StringComparer.OrdinalIgnoreCase);
}
