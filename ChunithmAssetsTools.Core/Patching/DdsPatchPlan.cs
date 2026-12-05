using ChunithmAssetsTools.Core.Dds;

namespace ChunithmAssetsTools.Core.Patching;

/// <summary>
/// A validated patch plan. The GUI uses this to compare sizes and show safety
/// information before applying the patch.
/// </summary>
public sealed class DdsPatchPlan
{
    public required string SourceFile { get; init; }

    public required string ModifiedDdsFile { get; init; }

    public required int Index { get; init; }

    public IReadOnlyList<EmbeddedDdsEntry> Entries { get; init; } = [];

    public EmbeddedDdsEntry? Target { get; init; }

    public int NewLength { get; init; }

    public DdsPatchErrorKind ErrorKind { get; init; }

    public string? Error { get; init; }

    public bool CanApply => Error is null && Target is not null;

    public bool RequiresForce => CanApply && NewLength < Target!.Length;

    public int PreservedBytes => CanApply ? Math.Max(0, Target!.Length - NewLength) : 0;
}

/// <summary>Result of a successful patch.</summary>
public sealed class DdsPatchResult
{
    public required string SourceFile { get; init; }

    public required int Index { get; init; }

    public required int Offset { get; init; }

    public required int OldLength { get; init; }

    public required int NewLength { get; init; }

    public string? BackupPath { get; init; }

    public bool BackupCreated { get; init; }

    public bool Shrink => NewLength < OldLength;

    public int PreservedBytes => Math.Max(0, OldLength - NewLength);
}
