namespace ChunithmAssetsTools.Core.Extraction;

/// <summary>Progress information for an extraction run.</summary>
/// <param name="CompletedFiles">Number of source files fully processed.</param>
/// <param name="TotalFiles">Total number of source files.</param>
/// <param name="CurrentFile">The source file currently being processed, if any.</param>
/// <param name="CompletedDds">Number of DDS textures written for the current file.</param>
/// <param name="TotalDds">Number of DDS textures found in the current file.</param>
/// <param name="Percent">Overall progress from 0 to 100.</param>
/// <param name="Message">Human readable status message.</param>
public readonly record struct DdsExtractionProgress(
    int CompletedFiles,
    int TotalFiles,
    string? CurrentFile,
    int CompletedDds,
    int TotalDds,
    double Percent,
    string Message);
