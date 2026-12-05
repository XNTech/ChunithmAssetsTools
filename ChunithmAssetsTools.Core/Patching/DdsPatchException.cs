namespace ChunithmAssetsTools.Core.Patching;

/// <summary>Categories of patch validation errors.</summary>
public enum DdsPatchErrorKind
{
    None = 0,
    UnsupportedFile,
    FileNotFound,
    IndexOutOfRange,
    NoEmbeddedDds,
    InvalidDds,
    DdsTooLarge,
}

/// <summary>Base class for patch errors.</summary>
public class DdsPatchException : Exception
{
    public DdsPatchException(string message)
        : base(message)
    {
    }
}

/// <summary>Thrown when a patch request is invalid.</summary>
public sealed class DdsPatchValidationException : DdsPatchException
{
    public DdsPatchValidationException(DdsPatchErrorKind kind, string message)
        : base(message)
    {
        Kind = kind;
    }

    public DdsPatchErrorKind Kind { get; }
}

/// <summary>
/// Thrown when the replacement texture is smaller than the original and
/// <see cref="DdsPatchOptions.ForceShrink"/> is false.
/// </summary>
public sealed class DdsPatchSizeMismatchException : DdsPatchException
{
    public DdsPatchSizeMismatchException(int index, int offset, int targetLength, int newLength)
        : base($"DDS 大小不匹配：原 {targetLength} 字节，新 {newLength} 字节。缩小修补需要确认。")
    {
        Index = index;
        Offset = offset;
        TargetLength = targetLength;
        NewLength = newLength;
    }

    public int Index { get; }

    public int Offset { get; }

    public int TargetLength { get; }

    public int NewLength { get; }

    public bool CanForce => NewLength < TargetLength;

    public int PreservedBytes => Math.Max(0, TargetLength - NewLength);
}
