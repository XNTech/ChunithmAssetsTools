using System.Buffers.Binary;
using System.Globalization;

namespace ChunithmAssetsTools.Core.Dds;

/// <summary>
/// Parsed metadata from a DDS file header. This type is immutable and never
/// touches the pixel data, so it is cheap to construct for file listings.
/// </summary>
public sealed class DdsFileMetadata
{
    private DdsFileMetadata()
    {
    }

    public uint DeclaredHeaderSize { get; private init; }
    public uint Flags { get; private init; }
    public uint Width { get; private init; }
    public uint Height { get; private init; }
    public uint PitchOrLinearSize { get; private init; }
    public uint Depth { get; private init; }
    public uint MipMapCount { get; private init; }

    public uint PixelFormatSize { get; private init; }
    public uint PixelFormatFlags { get; private init; }
    public uint FourCc { get; private init; }
    public uint RgbBitCount { get; private init; }
    public uint RMask { get; private init; }
    public uint GMask { get; private init; }
    public uint BMask { get; private init; }
    public uint AMask { get; private init; }

    public uint Caps { get; private init; }
    public uint Caps2 { get; private init; }

    /// <summary>True when the file has a DDS_HEADER_DXT10 extension header.</summary>
    public bool HasDx10Header { get; private init; }

    /// <summary>DXGI_FORMAT value from the DXT10 header. Only meaningful when <see cref="HasDx10Header"/> is true.</summary>
    public uint DxgiFormat { get; private init; }

    /// <summary>FourCC decoded as ASCII (without trailing NUL characters).</summary>
    public string FourCcText { get; private init; } = string.Empty;

    /// <summary>Human readable encoding name, for example "BC1 (DXT1)" or "32bpp RGBA (BGRA)".</summary>
    public string Encoding { get; private init; } = "未知格式";

    /// <summary>True when the DDS header declares an unsupported/incomplete DXT10 header.</summary>
    public bool HasBrokenDx10Header { get; private init; }

    /// <summary>Size of the header actually present in the file (128 or 148 bytes).</summary>
    public int HeaderSize => DdsConstants.BaseHeaderSize + (HasDx10Header ? DdsConstants.Dx10HeaderSize : 0);

    /// <summary>Number of mip levels, at least 1.</summary>
    public int MipLevels => MipMapCount == 0 ? 1 : checked((int)MipMapCount);

    public bool IsCompressed
    {
        get
        {
            if (HasDx10Header)
            {
                // DXGI 70-84 are BC1-BC5 variants (typeless/unorm/snorm),
                // 94-99 are BC6H/BC7 variants.
                return DxgiFormat is >= 70 and <= 84 or >= 94 and <= 99;
            }

            return (PixelFormatFlags & DdsConstants.DDPF_FOURCC) != 0;
        }
    }

    public bool IsRgb => (PixelFormatFlags & DdsConstants.DDPF_RGB) != 0;

    public string Resolution => $"{Width}x{Height}";

    /// <summary>Parses a DDS header located at the beginning of <paramref name="data"/>.</summary>
    public static DdsFileMetadata Parse(ReadOnlySpan<byte> data)
    {
        if (!TryParse(data, out var metadata, out var error))
        {
            throw new InvalidDataException(error ?? "无效的 DDS 文件格式");
        }

        return metadata!;
    }

    /// <summary>Parses a DDS header from a file.</summary>
    public static DdsFileMetadata ParseFile(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        Span<byte> header = stackalloc byte[DdsConstants.BaseHeaderSize + DdsConstants.Dx10HeaderSize];
        var read = stream.ReadAtLeast(header, DdsConstants.BaseHeaderSize, throwOnEndOfStream: false);
        return Parse(header[..read]);
    }

    /// <summary>
    /// Attempts to parse a DDS header. Returns false when the data is not a DDS
    /// file or the header is truncated.
    /// </summary>
    public static bool TryParse(ReadOnlySpan<byte> data, out DdsFileMetadata? metadata, out string? error)
    {
        metadata = null;
        error = null;

        if (data.Length < DdsConstants.BaseHeaderSize)
        {
            error = data.Length >= 4 && DdsConstants.HasMagic(data)
                ? "DDS 头不完整（文件可能已被截断）"
                : "无效的 DDS 文件格式";
            return false;
        }

        if (!DdsConstants.HasMagic(data))
        {
            error = "无效的 DDS 文件格式";
            return false;
        }

        try
        {
            var declaredHeaderSize = BinaryPrimitives.ReadUInt32LittleEndian(data[4..]);
            if (declaredHeaderSize != 124 && declaredHeaderSize != DdsConstants.BaseHeaderSize)
            {
                // 124 is the documented dwSize; some writers store 128 by mistake.
                if (declaredHeaderSize is < 124 or > 512)
                {
                    error = $"无效的 DDS 头长度: {declaredHeaderSize}";
                    return false;
                }
            }

            var flags = BinaryPrimitives.ReadUInt32LittleEndian(data[8..]);
            var height = BinaryPrimitives.ReadUInt32LittleEndian(data[12..]);
            var width = BinaryPrimitives.ReadUInt32LittleEndian(data[16..]);
            var pitchOrLinearSize = BinaryPrimitives.ReadUInt32LittleEndian(data[20..]);
            var depth = BinaryPrimitives.ReadUInt32LittleEndian(data[24..]);
            var mipMapCount = BinaryPrimitives.ReadUInt32LittleEndian(data[28..]);

            var pfSize = BinaryPrimitives.ReadUInt32LittleEndian(data[76..]);
            var pfFlags = BinaryPrimitives.ReadUInt32LittleEndian(data[80..]);
            var fourCc = BinaryPrimitives.ReadUInt32LittleEndian(data[84..]);
            var bitCount = BinaryPrimitives.ReadUInt32LittleEndian(data[88..]);
            var rMask = BinaryPrimitives.ReadUInt32LittleEndian(data[92..]);
            var gMask = BinaryPrimitives.ReadUInt32LittleEndian(data[96..]);
            var bMask = BinaryPrimitives.ReadUInt32LittleEndian(data[100..]);
            var aMask = BinaryPrimitives.ReadUInt32LittleEndian(data[104..]);

            if (width == 0 || height == 0)
            {
                error = "无效的 DDS 尺寸";
                return false;
            }

            var caps = BinaryPrimitives.ReadUInt32LittleEndian(data[108..]);
            var caps2 = BinaryPrimitives.ReadUInt32LittleEndian(data[112..]);

            var fourCcText = DecodeFourCc(fourCc);
            var hasDx10 = fourCcText == "DX10" && data.Length >= DdsConstants.BaseHeaderSize + DdsConstants.Dx10HeaderSize;
            var brokenDx10 = fourCcText == "DX10" && !hasDx10;
            var dxgiFormat = hasDx10
                ? BinaryPrimitives.ReadUInt32LittleEndian(data[128..])
                : 0u;

            var encoding = ParseEncoding(pfFlags, fourCcText, dxgiFormat, hasDx10, bitCount, rMask, gMask, bMask, aMask);
            if (brokenDx10)
            {
                encoding = "DX10 (解析失败)";
            }

            metadata = new DdsFileMetadata
            {
                DeclaredHeaderSize = declaredHeaderSize,
                Flags = flags,
                Width = width,
                Height = height,
                PitchOrLinearSize = pitchOrLinearSize,
                Depth = depth,
                MipMapCount = mipMapCount,
                PixelFormatSize = pfSize,
                PixelFormatFlags = pfFlags,
                FourCc = fourCc,
                RgbBitCount = bitCount,
                RMask = rMask,
                GMask = gMask,
                BMask = bMask,
                AMask = aMask,
                Caps = caps,
                Caps2 = caps2,
                HasDx10Header = hasDx10,
                DxgiFormat = dxgiFormat,
                FourCcText = fourCcText,
                Encoding = encoding,
                HasBrokenDx10Header = brokenDx10,
            };
            return true;
        }
        catch (Exception ex) when (ex is ArgumentOutOfRangeException or OverflowException)
        {
            error = $"DDS 头解析失败: {ex.Message}";
            return false;
        }
    }

    private static string DecodeFourCc(uint fourCc)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, fourCc);
        var text = System.Text.Encoding.ASCII.GetString(bytes).TrimEnd('\0');
        return text;
    }

    private static string ParseEncoding(
        uint pfFlags,
        string fourCcText,
        uint dxgiFormat,
        bool hasDx10,
        uint bitCount,
        uint rMask,
        uint gMask,
        uint bMask,
        uint aMask)
    {
        if ((pfFlags & DdsConstants.DDPF_FOURCC) != 0)
        {
            if (fourCcText == "DX10")
            {
                return hasDx10 ? GetDxgiFormatName(dxgiFormat) : "DX10 (解析失败)";
            }

            return fourCcText switch
            {
                "DXT1" => "BC1 (DXT1)",
                "DXT2" => "BC2 (DXT2)",
                "DXT3" => "BC2 (DXT3)",
                "DXT4" => "BC3 (DXT4)",
                "DXT5" => "BC3 (DXT5)",
                "BC4U" => "BC4_UNORM",
                "BC4S" => "BC4_SNORM",
                "BC5U" => "BC5_UNORM",
                "BC5S" => "BC5_SNORM",
                "ATI1" => "BC4 (ATI1)",
                "ATI2" => "BC5 (ATI2)",
                "BC6H" => "BC6H",
                "BC7" => "BC7",
                _ => string.IsNullOrEmpty(fourCcText) ? "未知格式" : fourCcText,
            };
        }

        if ((pfFlags & DdsConstants.DDPF_LUMINANCE) != 0)
        {
            var bits = bitCount == 0 ? 8 : bitCount;
            return (aMask != 0)
                ? $"{bits}bpp 亮度 + Alpha"
                : $"{bits}bpp 亮度";
        }

        if ((pfFlags & DdsConstants.DDPF_ALPHA) != 0)
        {
            return $"{bitCount}bpp Alpha";
        }

        if ((pfFlags & DdsConstants.DDPF_RGB) != 0)
        {
            var format = bitCount switch
            {
                32 => aMask != 0 ? "32bpp RGBA" : "32bpp RGBx",
                24 => "24bpp RGB",
                16 => "16bpp RGB",
                _ => $"{bitCount}bpp RGB",
            };

            var layout = (rMask, gMask, bMask) switch
            {
                (0x00FF0000, 0x0000FF00, 0x000000FF) => "BGRA",
                (0x000000FF, 0x0000FF00, 0x00FF0000) => "RGBA",
                (0x0000F800, 0x000007E0, 0x0000001F) => "R5G6B5",
                (0x00007C00, 0x000003E0, 0x0000001F) => "A1R5G5B5",
                (0x0000F800, 0x000007C0, 0x0000001F) => "R5G5B5",
                _ => string.Empty,
            };

            return string.IsNullOrEmpty(layout) ? format : $"{format} ({layout})";
        }

        return "未知格式";
    }

    /// <summary>Maps a DXGI_FORMAT value to its canonical name.</summary>
    public static string GetDxgiFormatName(uint format)
    {
        return format switch
        {
            0 => "DXGI_FORMAT_UNKNOWN",
            1 => "R32G32B32A32_FLOAT",
            2 => "R32G32B32A32_UINT",
            3 => "R32G32B32A32_SINT",
            6 => "R32G32B32_FLOAT",
            10 => "R16G16B16A16_FLOAT",
            11 => "R16G16B16A16_UNORM",
            12 => "R16G16B16A16_UINT",
            13 => "R16G16B16A16_SNORM",
            14 => "R16G16B16A16_SINT",
            23 => "R10G10B10A2_TYPELESS",
            24 => "R10G10B10A2_UNORM",
            25 => "R10G10B10A2_UINT",
            26 => "R11G11B10_FLOAT",
            27 => "R8G8B8A8_TYPELESS",
            28 => "R8G8B8A8_UNORM",
            29 => "R8G8B8A8_UNORM_SRGB",
            30 => "R8G8B8A8_UINT",
            31 => "R8G8B8A8_SNORM",
            32 => "R8G8B8A8_SINT",
            49 => "R8G8_UNORM",
            61 => "R8_UNORM",
            70 => "BC1_TYPELESS",
            71 => "BC1_UNORM",
            72 => "BC1_UNORM_SRGB",
            73 => "BC2_TYPELESS",
            74 => "BC2_UNORM",
            75 => "BC2_UNORM_SRGB",
            76 => "BC3_TYPELESS",
            77 => "BC3_UNORM",
            78 => "BC3_UNORM_SRGB",
            79 => "BC4_TYPELESS",
            80 => "BC4_UNORM",
            81 => "BC4_SNORM",
            82 => "BC5_TYPELESS",
            83 => "BC5_UNORM",
            84 => "BC5_SNORM",
            85 => "B5G6R5_UNORM",
            86 => "B5G5R5A1_UNORM",
            87 => "B8G8R8A8_UNORM",
            88 => "B8G8R8X8_UNORM",
            90 => "B8G8R8A8_TYPELESS",
            91 => "B8G8R8A8_UNORM_SRGB",
            92 => "B8G8R8X8_TYPELESS",
            93 => "B8G8R8X8_UNORM_SRGB",
            94 => "BC6H_TYPELESS",
            95 => "BC6H_UF16",
            96 => "BC6H_SF16",
            97 => "BC7_TYPELESS",
            98 => "BC7_UNORM",
            99 => "BC7_UNORM_SRGB",
            _ => $"DXGI_FORMAT_{format.ToString(CultureInfo.InvariantCulture)}",
        };
    }
}
