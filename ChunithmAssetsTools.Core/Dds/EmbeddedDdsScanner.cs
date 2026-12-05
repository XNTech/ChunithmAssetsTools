namespace ChunithmAssetsTools.Core.Dds;

/// <summary>
/// Scans .afb / .svo containers for embedded DDS textures.
/// </summary>
public static class EmbeddedDdsScanner
{
    private static readonly byte[] PofMarker = "POF"u8.ToArray();

    /// <summary>
    /// Scans a container buffer. Set <paramref name="isAfb"/> to true for .afb
    /// files so the trailing "POF" marker can terminate the last texture.
    /// </summary>
    public static IReadOnlyList<EmbeddedDdsEntry> Scan(byte[] data, bool isAfb)
    {
        ArgumentNullException.ThrowIfNull(data);
        return Scan(data.AsSpan(), isAfb);
    }

    /// <summary>
    /// Scans a container buffer. Set <paramref name="isAfb"/> to true for .afb
    /// files so the trailing "POF" marker can terminate the last texture.
    /// </summary>
    public static IReadOnlyList<EmbeddedDdsEntry> Scan(ReadOnlySpan<byte> data, bool isAfb)
    {
        var entries = new List<EmbeddedDdsEntry>();
        var position = 0;

        while (position <= data.Length - 4)
        {
            if (!DdsConstants.HasMagic(data[position..]))
            {
                position++;
                continue;
            }

            var nextDdsPosition = FindNextDdsHeader(data, position + 4);
            var endPosition = nextDdsPosition >= 0 ? nextDdsPosition : data.Length;

            // The last texture of an AFB file ends at the "POF" marker.
            if (isAfb && nextDdsPosition < 0)
            {
                var pofPosition = FindPofMarker(data, position + 4);
                if (pofPosition >= 0)
                {
                    endPosition = pofPosition;
                }
            }

            var length = endPosition - position;
            if (length <= 0)
            {
                position++;
                continue;
            }

            DdsFileMetadata.TryParse(data.Slice(position, length), out var metadata, out var parseError);
            entries.Add(new EmbeddedDdsEntry(
                entries.Count + 1,
                position,
                length,
                metadata,
                metadata is null ? parseError ?? "无效的 DDS 头" : null));

            position = endPosition;
        }

        return entries;
    }

    /// <summary>Scans a container file, inferring AFB/SVO from the extension.</summary>
    public static IReadOnlyList<EmbeddedDdsEntry> ScanFile(string filePath)
    {
        var data = File.ReadAllBytes(filePath);
        return Scan(data, IsAfbFile(filePath));
    }

    /// <summary>True for the .afb extension (case-insensitive).</summary>
    public static bool IsAfbFile(string filePath)
    {
        return string.Equals(Path.GetExtension(filePath), ".afb", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True for the .svo extension (case-insensitive).</summary>
    public static bool IsSvoFile(string filePath)
    {
        return string.Equals(Path.GetExtension(filePath), ".svo", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True for a supported container extension.</summary>
    public static bool IsContainerFile(string filePath)
    {
        return IsAfbFile(filePath) || IsSvoFile(filePath);
    }

    private static int FindNextDdsHeader(ReadOnlySpan<byte> data, int startPosition)
    {
        for (var i = startPosition; i <= data.Length - 4; i++)
        {
            if (DdsConstants.HasMagic(data[i..]))
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindPofMarker(ReadOnlySpan<byte> data, int startPosition)
    {
        for (var i = startPosition; i <= data.Length - PofMarker.Length; i++)
        {
            if (data[i] == (byte)'P' && data[i + 1] == (byte)'O' && data[i + 2] == (byte)'F')
            {
                return i;
            }
        }

        return -1;
    }
}
