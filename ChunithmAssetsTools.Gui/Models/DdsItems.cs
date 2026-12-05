using ChunithmAssetsTools.Core.Analysis;
using ChunithmAssetsTools.Core.Dds;
using ChunithmAssetsTools.Core.Extraction;

namespace ChunithmAssetsTools.Gui.Models;

/// <summary>A DDS texture embedded in an AFB/SVO file.</summary>
public sealed class DdsEntryItem
{
    public DdsEntryItem(string sourceFile, EmbeddedDdsEntry entry)
    {
        SourceFile = sourceFile;
        Entry = entry;
    }

    public string SourceFile { get; }

    public EmbeddedDdsEntry Entry { get; }

    public int Index => Entry.Index;

    public string IndexText => $"#{Entry.Index}";

    public string OffsetText => Entry.OffsetText;

    public string LengthText => Entry.LengthText;

    public string Format => Entry.Format;

    public string Resolution => Entry.Resolution;

    public string Mipmaps => Entry.MipLevels.ToString();

    public bool HasMetadata => Entry.HasMetadata;
}

/// <summary>A .dds file produced by the extractor.</summary>
public sealed class ExtractedFileItem
{
    public ExtractedFileItem(ExtractedDdsFile file)
    {
        File = file;
    }

    public ExtractedDdsFile File { get; }

    public string FileName => Path.GetFileName(File.OutputPath);

    public string SourceName => Path.GetFileName(File.SourceFile);

    public string Format => File.Metadata?.Encoding ?? "-";

    public string Resolution => File.Metadata?.Resolution ?? "-";

    public string Mipmaps => File.Metadata?.MipLevels.ToString() ?? "-";

    public string SizeText => DdsByteSize.Format(File.Length);

    public string FullPath => File.OutputPath;
}

/// <summary>A row in the analysis table.</summary>
public sealed class AnalysisRowItem
{
    public AnalysisRowItem(DdsAnalysisRecord record)
    {
        Record = record;
    }

    public DdsAnalysisRecord Record { get; }

    public string RelativePath => Record.RelativePath;

    public string Encoding => Record.Encoding;

    public string Resolution => Record.Resolution;

    public string Mipmaps => Record.MipmapLevels.ToString();

    public string SizeText => Record.FileSizeText;

    public bool IsError => Record.IsError;

    public string FullPath => Record.FullPath;

    public string SearchText => $"{RelativePath} {Encoding} {Resolution}".ToLowerInvariant();
}

/// <summary>Aggregated encoding count shown above the analysis list.</summary>
public sealed class EncodingCountItem
{
    public EncodingCountItem(string encoding, int count)
    {
        Encoding = encoding;
        Count = count;
    }

    public string Encoding { get; }

    public int Count { get; }

    public string Label => $"{Encoding} · {Count}";
}
