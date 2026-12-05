namespace ChunithmAssetsTools.Core.Dds;

/// <summary>
/// A DDS payload embedded inside an .afb or .svo container.
/// </summary>
/// <remarks>
/// AFB/SVO files do not store an explicit length for each embedded texture, so
/// the length is derived from the next "DDS " magic (or the "POF" marker for
/// the last texture of an AFB file). This mirrors the original CLI tools.
/// </remarks>
public sealed class EmbeddedDdsEntry
{
    public EmbeddedDdsEntry(
        int index,
        int offset,
        int length,
        DdsFileMetadata? metadata,
        string? parseError)
    {
        Index = index;
        Offset = offset;
        Length = length;
        Metadata = metadata;
        ParseError = parseError;
    }

    /// <summary>One-based index, matching the index used by the patcher CLI.</summary>
    public int Index { get; }

    /// <summary>Offset of the "DDS " magic inside the container.</summary>
    public int Offset { get; }

    /// <summary>Payload length in bytes, including trailing container bytes.</summary>
    public int Length { get; }

    public int EndOffset => Offset + Length;

    public DdsFileMetadata? Metadata { get; }

    /// <summary>Non-null when the DDS magic is present but the header is invalid.</summary>
    public string? ParseError { get; }

    public bool HasMetadata => Metadata is not null;

    public string Format => Metadata?.Encoding ?? "无法解析";

    public string Resolution => Metadata is not null ? Metadata.Resolution : "-";

    public uint MipLevels => Metadata?.MipMapCount ?? 0;

    public string OffsetText => $"0x{Offset:X8}";

    public string LengthText => FormatBytes(Length);

    /// <summary>Copies this payload out of a container buffer.</summary>
    public byte[] CopyFrom(byte[] container)
    {
        ArgumentNullException.ThrowIfNull(container);
        return CopyFrom(container.AsSpan());
    }

    /// <summary>Copies this payload out of a container buffer.</summary>
    public byte[] CopyFrom(ReadOnlySpan<byte> container)
    {
        if (Offset < 0 || Length < 0 || Offset + Length > container.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(container), "DDS 数据超出容器范围");
        }

        return container.Slice(Offset, Length).ToArray();
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:0.#} KB";
        }

        return $"{bytes / (1024.0 * 1024.0):0.##} MB";
    }
}
