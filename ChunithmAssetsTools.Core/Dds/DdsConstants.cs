namespace ChunithmAssetsTools.Core.Dds;

/// <summary>
/// Constants used by the Microsoft DirectDraw Surface (DDS) file format.
/// </summary>
public static class DdsConstants
{
    /// <summary>The DDS magic value ("DDS " little-endian).</summary>
    public const uint Magic = 0x20534444;

    /// <summary>The four ASCII bytes that start every DDS file.</summary>
    public static ReadOnlySpan<byte> MagicBytes => "DDS "u8;

    /// <summary>Size of the base DDS_HEADER structure.</summary>
    public const int BaseHeaderSize = 128;

    /// <summary>Size of the DDS_HEADER_DXT10 structure.</summary>
    public const int Dx10HeaderSize = 20;

    // DDS_HEADER.dwFlags
    public const uint DDSD_CAPS = 0x00000001;
    public const uint DDSD_HEIGHT = 0x00000002;
    public const uint DDSD_WIDTH = 0x00000004;
    public const uint DDSD_PITCH = 0x00000008;
    public const uint DDSD_PIXELFORMAT = 0x00001000;
    public const uint DDSD_MIPMAPCOUNT = 0x00020000;
    public const uint DDSD_LINEARSIZE = 0x00080000;
    public const uint DDSD_DEPTH = 0x00800000;

    // DDS_PIXELFORMAT.dwFlags
    public const uint DDPF_ALPHAPIXELS = 0x00000001;
    public const uint DDPF_ALPHA = 0x00000002;
    public const uint DDPF_FOURCC = 0x00000004;
    public const uint DDPF_PALETTEINDEXED8 = 0x00000020;
    public const uint DDPF_RGB = 0x00000040;
    public const uint DDPF_YUV = 0x00000200;
    public const uint DDPF_LUMINANCE = 0x00020000;

    /// <summary>The "DX10" FourCC value.</summary>
    public const uint FourCcDx10 = 0x30315844;

    /// <summary>Returns true when the span starts with the DDS magic value.</summary>
    public static bool HasMagic(ReadOnlySpan<byte> data)
    {
        return data.Length >= 4 && data[0] == (byte)'D' && data[1] == (byte)'D'
            && data[2] == (byte)'S' && data[3] == (byte)' ';
    }
}
