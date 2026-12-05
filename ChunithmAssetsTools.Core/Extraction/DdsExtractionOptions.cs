namespace ChunithmAssetsTools.Core.Extraction;

/// <summary>Options controlling how embedded DDS textures are extracted.</summary>
public sealed class DdsExtractionOptions
{
    /// <summary>Recurse into subdirectories when a folder is used as a source.</summary>
    public bool Recursive { get; set; }

    /// <summary>
    /// Optional output root. When empty, textures are written next to each
    /// source file (in a "&lt;name&gt;_extracted" folder).
    /// </summary>
    public string? OutputDirectory { get; set; }

    /// <summary>
    /// Write all textures directly into <see cref="OutputDirectory"/> instead of
    /// creating a per-source subfolder. Matches the CLI "OutputMode" setting.
    /// </summary>
    public bool FlattenOutput { get; set; }

    /// <summary>Overwrite existing .dds files. When false, existing files are skipped.</summary>
    public bool OverwriteExisting { get; set; } = true;
}
