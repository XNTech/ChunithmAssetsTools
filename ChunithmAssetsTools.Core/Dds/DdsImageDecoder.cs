using System.Buffers.Binary;
using System.Numerics;

namespace ChunithmAssetsTools.Core.Dds;

/// <summary>A decoded DDS image as tightly packed BGRA8888 pixels (row-major, top-down).</summary>
public sealed class DdsImage
{
    public DdsImage(int width, int height, byte[] bgra32)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "图像尺寸必须大于 0");
        }

        if (bgra32.Length != checked(width * height * 4))
        {
            throw new ArgumentException("像素缓冲区长度与图像尺寸不匹配", nameof(bgra32));
        }

        Width = width;
        Height = height;
        Bgra32 = bgra32;
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>BGRA8888 pixels, 4 bytes per pixel.</summary>
    public byte[] Bgra32 { get; }
}

public readonly record struct DdsDecodeResult(DdsImage? Image, string? Error)
{
    public bool Success => Image is not null;

    public static DdsDecodeResult Fail(string error) => new(null, error);

    public static DdsDecodeResult Ok(DdsImage image) => new(image, null);
}

/// <summary>
/// A small software DDS decoder used for GUI previews. It supports the formats
/// commonly found in Chunithm assets: BC1/BC2/BC3/BC4/BC5 and uncompressed
/// RGB(A)/luminance formats. BC6H and BC7 are intentionally not supported.
/// </summary>
public static class DdsImageDecoder
{
    /// <summary>Guard against absurd textures that would exhaust GUI memory.</summary>
    private const long MaxPixels = 32L * 1024 * 1024;

    public static DdsDecodeResult Decode(ReadOnlySpan<byte> data)
    {
        if (!DdsFileMetadata.TryParse(data, out var metadata, out var error))
        {
            return DdsDecodeResult.Fail(error ?? "无效的 DDS 文件格式");
        }

        var width = checked((int)metadata!.Width);
        var height = checked((int)metadata.Height);
        if ((long)width * height > MaxPixels)
        {
            return DdsDecodeResult.Fail($"图像尺寸过大，无法预览 ({width}x{height})");
        }

        try
        {
            return metadata.IsCompressed
                ? DecodeCompressed(data, metadata, width, height)
                : DecodeUncompressed(data, metadata, width, height);
        }
        catch (Exception ex) when (ex is ArgumentOutOfRangeException or IndexOutOfRangeException or OverflowException)
        {
            return DdsDecodeResult.Fail($"DDS 解码失败: {ex.Message}");
        }
    }

    public static DdsDecodeResult Decode(byte[] data, int offset, int count)
    {
        if (offset < 0 || count < 0 || offset + count > data.Length)
        {
            return DdsDecodeResult.Fail("DDS 数据范围无效");
        }

        return Decode(data.AsSpan(offset, count));
    }

    private enum BlockFormat
    {
        Bc1,
        Bc2,
        Bc3,
        Bc4,
        Bc5,
    }

    private static DdsDecodeResult DecodeCompressed(
        ReadOnlySpan<byte> data,
        DdsFileMetadata metadata,
        int width,
        int height)
    {
        var format = ResolveBlockFormat(metadata);
        if (format is null)
        {
            return DdsDecodeResult.Fail($"暂不支持预览 {metadata.Encoding} 格式（提取与修补不受影响）");
        }

        var blockBytes = format is BlockFormat.Bc1 or BlockFormat.Bc4 ? 8 : 16;
        var blocksX = Math.Max(1, (width + 3) / 4);
        var blocksY = Math.Max(1, (height + 3) / 4);
        var required = (long)metadata.HeaderSize + (long)blocksX * blocksY * blockBytes;
        if (required > data.Length)
        {
            return DdsDecodeResult.Fail($"DDS 数据不完整（需要 {required} 字节，实际 {data.Length} 字节）");
        }

        var pixels = new byte[checked(width * height * 4)];
        var source = metadata.HeaderSize;
        Span<byte> blockPixels = stackalloc byte[64];

        for (var blockY = 0; blockY < blocksY; blockY++)
        {
            for (var blockX = 0; blockX < blocksX; blockX++)
            {
                var block = data.Slice(source, blockBytes);
                DecodeBlock(format.Value, block, blockPixels);

                BlitBlock(
                    pixels,
                    width,
                    height,
                    blockPixels,
                    blockX * 4,
                    blockY * 4);

                source += blockBytes;
            }
        }

        return DdsDecodeResult.Ok(new DdsImage(width, height, pixels));
    }

    private static BlockFormat? ResolveBlockFormat(DdsFileMetadata metadata)
    {
        if (metadata.HasDx10Header)
        {
            return metadata.DxgiFormat switch
            {
                70 or 71 or 72 => BlockFormat.Bc1,
                73 or 74 or 75 => BlockFormat.Bc2,
                76 or 77 or 78 => BlockFormat.Bc3,
                79 or 80 or 81 => BlockFormat.Bc4,
                82 or 83 or 84 => BlockFormat.Bc5,
                _ => null,
            };
        }

        return metadata.FourCcText switch
        {
            "DXT1" => BlockFormat.Bc1,
            "DXT2" or "DXT3" => BlockFormat.Bc2,
            "DXT4" or "DXT5" => BlockFormat.Bc3,
            "ATI1" or "BC4U" or "BC4S" => BlockFormat.Bc4,
            "ATI2" or "BC5U" or "BC5S" => BlockFormat.Bc5,
            _ => null,
        };
    }

    private static void DecodeBlock(BlockFormat format, ReadOnlySpan<byte> block, Span<byte> pixels)
    {
        switch (format)
        {
            case BlockFormat.Bc1:
                DecodeColorBlock(block, forceFourColor: false, pixels);
                break;

            case BlockFormat.Bc2:
                DecodeBc2(block, pixels);
                break;

            case BlockFormat.Bc3:
                DecodeBc3(block, pixels);
                break;

            case BlockFormat.Bc4:
                DecodeBc4(block, pixels);
                break;

            case BlockFormat.Bc5:
                DecodeBc5(block, pixels);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(format));
        }
    }

    private static void DecodeBc2(ReadOnlySpan<byte> block, Span<byte> pixels)
    {
        Span<byte> alphas = stackalloc byte[16];
        DecodeNibbleAlpha(block[..8], alphas);
        DecodeColorBlock(block.Slice(8, 8), forceFourColor: true, pixels);

        for (var i = 0; i < 16; i++)
        {
            pixels[i * 4 + 3] = alphas[i];
        }
    }

    private static void DecodeBc3(ReadOnlySpan<byte> block, Span<byte> pixels)
    {
        Span<byte> alphas = stackalloc byte[16];
        DecodePaletteAlpha(block[..8], alphas);
        DecodeColorBlock(block.Slice(8, 8), forceFourColor: true, pixels);

        for (var i = 0; i < 16; i++)
        {
            pixels[i * 4 + 3] = alphas[i];
        }
    }

    private static void DecodeBc4(ReadOnlySpan<byte> block, Span<byte> pixels)
    {
        Span<byte> alphas = stackalloc byte[16];
        DecodePaletteAlpha(block, alphas);

        for (var i = 0; i < 16; i++)
        {
            var value = alphas[i];
            pixels[i * 4] = value;
            pixels[i * 4 + 1] = value;
            pixels[i * 4 + 2] = value;
            pixels[i * 4 + 3] = 255;
        }
    }

    private static void DecodeBc5(ReadOnlySpan<byte> block, Span<byte> pixels)
    {
        Span<byte> red = stackalloc byte[16];
        Span<byte> green = stackalloc byte[16];
        DecodePaletteAlpha(block[..8], red);
        DecodePaletteAlpha(block.Slice(8, 8), green);

        for (var i = 0; i < 16; i++)
        {
            pixels[i * 4] = 0;
            pixels[i * 4 + 1] = green[i];
            pixels[i * 4 + 2] = red[i];
            pixels[i * 4 + 3] = 255;
        }
    }

    private static void DecodeColorBlock(ReadOnlySpan<byte> block, bool forceFourColor, Span<byte> pixels)
    {
        if (block.Length < 8)
        {
            throw new ArgumentException("BC 颜色块数据不完整", nameof(block));
        }

        var color0 = BinaryPrimitives.ReadUInt16LittleEndian(block);
        var color1 = BinaryPrimitives.ReadUInt16LittleEndian(block[2..]);
        var indices = BinaryPrimitives.ReadUInt32LittleEndian(block[4..]);

        Span<byte> palette = stackalloc byte[16];
        Rgb565ToBgra(color0, palette[..4]);
        Rgb565ToBgra(color1, palette.Slice(4, 4));

        var threeColorMode = !forceFourColor && color0 <= color1;
        if (threeColorMode)
        {
            for (var channel = 0; channel < 4; channel++)
            {
                palette[8 + channel] = (byte)((palette[channel] + palette[4 + channel] + 1) / 2);
            }

            palette[12] = 0;
            palette[13] = 0;
            palette[14] = 0;
            palette[15] = 0;
        }
        else
        {
            for (var channel = 0; channel < 4; channel++)
            {
                palette[8 + channel] = (byte)((2 * palette[channel] + palette[4 + channel] + 1) / 3);
                palette[12 + channel] = (byte)((palette[channel] + 2 * palette[4 + channel] + 1) / 3);
            }
        }

        for (var i = 0; i < 16; i++)
        {
            var index = (int)((indices >> (i * 2)) & 0x3);
            if (threeColorMode && index == 3)
            {
                pixels.Slice(i * 4, 4).Clear();
            }
            else
            {
                palette.Slice(index * 4, 4).CopyTo(pixels.Slice(i * 4, 4));
            }
        }
    }

    private static void Rgb565ToBgra(ushort value, Span<byte> bgra)
    {
        bgra[0] = (byte)((value & 0x1F) * 255 / 31);          // B
        bgra[1] = (byte)(((value >> 5) & 0x3F) * 255 / 63);   // G
        bgra[2] = (byte)(((value >> 11) & 0x1F) * 255 / 31);  // R
        bgra[3] = 255;
    }

    private static void DecodeNibbleAlpha(ReadOnlySpan<byte> block, Span<byte> alphas)
    {
        for (var i = 0; i < 16; i++)
        {
            var nibble = (block[i / 2] >> ((i % 2) * 4)) & 0xF;
            alphas[i] = (byte)(nibble * 17);
        }
    }

    private static void DecodePaletteAlpha(ReadOnlySpan<byte> block, Span<byte> alphas)
    {
        if (block.Length < 8)
        {
            throw new ArgumentException("BC Alpha 块数据不完整", nameof(block));
        }

        var alpha0 = block[0];
        var alpha1 = block[1];
        Span<byte> palette = stackalloc byte[8];
        palette[0] = alpha0;
        palette[1] = alpha1;

        if (alpha0 > alpha1)
        {
            for (var i = 1; i <= 6; i++)
            {
                palette[i + 1] = (byte)(((7 - i) * alpha0 + i * alpha1 + 3) / 7);
            }
        }
        else
        {
            for (var i = 1; i <= 4; i++)
            {
                palette[i + 1] = (byte)(((5 - i) * alpha0 + i * alpha1 + 2) / 5);
            }

            palette[6] = 0;
            palette[7] = 255;
        }

        ulong bits = 0;
        for (var i = 0; i < 6; i++)
        {
            bits |= (ulong)block[2 + i] << (8 * i);
        }

        for (var i = 0; i < 16; i++)
        {
            var index = (int)((bits >> (i * 3)) & 0x7);
            alphas[i] = palette[index];
        }
    }

    private static void BlitBlock(
        byte[] destination,
        int imageWidth,
        int imageHeight,
        ReadOnlySpan<byte> block,
        int x0,
        int y0)
    {
        for (var y = 0; y < 4; y++)
        {
            var destinationY = y0 + y;
            if (destinationY >= imageHeight)
            {
                break;
            }

            for (var x = 0; x < 4; x++)
            {
                var destinationX = x0 + x;
                if (destinationX >= imageWidth)
                {
                    break;
                }

                var blockIndex = (y * 4 + x) * 4;
                var destinationIndex = (destinationY * imageWidth + destinationX) * 4;
                block.Slice(blockIndex, 4).CopyTo(destination.AsSpan(destinationIndex, 4));
            }
        }
    }

    private static DdsDecodeResult DecodeUncompressed(
        ReadOnlySpan<byte> data,
        DdsFileMetadata metadata,
        int width,
        int height)
    {
        if (!TryGetUncompressedLayout(metadata, out var layout, out var error))
        {
            return DdsDecodeResult.Fail(error ?? $"暂不支持预览 {metadata.Encoding} 格式");
        }

        var bytesPerPixel = layout.BytesPerPixel;
        var rowPitch = (long)width * bytesPerPixel;
        if ((metadata.Flags & DdsConstants.DDSD_PITCH) != 0
            && metadata.PitchOrLinearSize >= rowPitch
            && metadata.PitchOrLinearSize < int.MaxValue)
        {
            rowPitch = metadata.PitchOrLinearSize;
        }

        var required = (long)metadata.HeaderSize + rowPitch * height;
        if (required > data.Length)
        {
            return DdsDecodeResult.Fail($"DDS 数据不完整（需要 {required} 字节，实际 {data.Length} 字节）");
        }

        var pixels = new byte[checked(width * height * 4)];
        var header = metadata.HeaderSize;

        for (var y = 0; y < height; y++)
        {
            var rowStart = header + (int)(y * rowPitch);
            for (var x = 0; x < width; x++)
            {
                var sourceIndex = rowStart + x * bytesPerPixel;
                var value = bytesPerPixel switch
                {
                    1 => data[sourceIndex],
                    2 => BinaryPrimitives.ReadUInt16LittleEndian(data[sourceIndex..]),
                    3 => (uint)(data[sourceIndex]
                                | (data[sourceIndex + 1] << 8)
                                | (data[sourceIndex + 2] << 16)),
                    4 => BinaryPrimitives.ReadUInt32LittleEndian(data[sourceIndex..]),
                    _ => 0u,
                };

                var destinationIndex = (y * width + x) * 4;

                if (layout.Luminance)
                {
                    var luminance = layout.LuminanceMask != 0
                        ? ExtractChannel(value, layout.LuminanceMask)
                        : (byte)(bytesPerPixel == 1 ? value : value >> 8);
                    pixels[destinationIndex] = luminance;
                    pixels[destinationIndex + 1] = luminance;
                    pixels[destinationIndex + 2] = luminance;
                    pixels[destinationIndex + 3] = layout.AlphaMask != 0
                        ? ExtractChannel(value, layout.AlphaMask)
                        : (byte)255;
                }
                else
                {
                    pixels[destinationIndex] = layout.BlueMask != 0
                        ? ExtractChannel(value, layout.BlueMask)
                        : (byte)0;
                    pixels[destinationIndex + 1] = layout.GreenMask != 0
                        ? ExtractChannel(value, layout.GreenMask)
                        : (byte)0;
                    pixels[destinationIndex + 2] = layout.RedMask != 0
                        ? ExtractChannel(value, layout.RedMask)
                        : (byte)0;
                    pixels[destinationIndex + 3] = layout.AlphaMask != 0
                        ? ExtractChannel(value, layout.AlphaMask)
                        : (byte)255;
                }
            }
        }

        return DdsDecodeResult.Ok(new DdsImage(width, height, pixels));
    }

    private static bool TryGetUncompressedLayout(
        DdsFileMetadata metadata,
        out UncompressedLayout layout,
        out string? error)
    {
        layout = default;
        error = null;

        if (metadata.HasDx10Header)
        {
            switch (metadata.DxgiFormat)
            {
                case 27:
                case 28:
                case 29:
                    layout = new UncompressedLayout(4, 0x000000FF, 0x0000FF00, 0x00FF0000, 0xFF000000);
                    return true;

                case 87:
                case 90:
                case 91:
                    layout = new UncompressedLayout(4, 0x00FF0000, 0x0000FF00, 0x000000FF, 0xFF000000);
                    return true;

                case 88:
                case 92:
                case 93:
                    layout = new UncompressedLayout(4, 0x00FF0000, 0x0000FF00, 0x000000FF, 0);
                    return true;

                case 85:
                    layout = new UncompressedLayout(2, 0xF800, 0x07E0, 0x001F, 0);
                    return true;

                case 86:
                    layout = new UncompressedLayout(2, 0x7C00, 0x03E0, 0x001F, 0x8000);
                    return true;

                default:
                    error = $"暂不支持预览 {metadata.Encoding} 格式（提取与修补不受影响）";
                    return false;
            }
        }

        if ((metadata.PixelFormatFlags & DdsConstants.DDPF_PALETTEINDEXED8) != 0)
        {
            error = "索引色 DDS 暂不支持预览（提取与修补不受影响）";
            return false;
        }

        if ((metadata.PixelFormatFlags & DdsConstants.DDPF_LUMINANCE) != 0)
        {
            var bits = metadata.RgbBitCount == 0 ? 8 : (int)metadata.RgbBitCount;
            if (bits is not (8 or 16))
            {
                error = $"暂不支持 {bits}bpp 亮度格式预览";
                return false;
            }

            layout = new UncompressedLayout(
                bits / 8,
                0,
                0,
                0,
                metadata.AMask,
                Luminance: true,
                LuminanceMask: bits == 8 ? 0xFFu : 0xFFFFu);
            return true;
        }

        if ((metadata.PixelFormatFlags & DdsConstants.DDPF_ALPHA) != 0)
        {
            var bits = metadata.RgbBitCount == 0 ? 8 : (int)metadata.RgbBitCount;
            if (bits is not (8 or 16))
            {
                error = $"暂不支持 {bits}bpp Alpha 格式预览";
                return false;
            }

            layout = new UncompressedLayout(
                bits / 8,
                0,
                0,
                0,
                bits == 8 ? 0xFFu : 0xFFFFu,
                Luminance: true,
                LuminanceMask: bits == 8 ? 0xFFu : 0xFFFFu);
            return true;
        }

        var bitCount = (int)metadata.RgbBitCount;
        var bytesPerPixel = bitCount / 8;
        if (bytesPerPixel is < 1 or > 4 || bitCount % 8 != 0)
        {
            error = $"暂不支持 {metadata.RgbBitCount}bpp 格式预览";
            return false;
        }

        if (metadata.PixelFormatFlags == 0 && bitCount == 0)
        {
            error = $"暂不支持预览 {metadata.Encoding} 格式（提取与修补不受影响）";
            return false;
        }

        uint redMask = metadata.RMask;
        uint greenMask = metadata.GMask;
        uint blueMask = metadata.BMask;
        uint alphaMask = metadata.AMask;

        if (redMask == 0 && greenMask == 0 && blueMask == 0)
        {
            // Some writers omit masks for plain 24/32bpp files. Assume the
            // conventional byte order: B, G, R, [A].
            switch (bytesPerPixel)
            {
                case 4:
                    redMask = 0x00FF0000;
                    greenMask = 0x0000FF00;
                    blueMask = 0x000000FF;
                    alphaMask = 0xFF000000;
                    break;
                case 3:
                    redMask = 0x00FF0000;
                    greenMask = 0x0000FF00;
                    blueMask = 0x000000FF;
                    break;
                case 2:
                    redMask = 0xF800;
                    greenMask = 0x07E0;
                    blueMask = 0x001F;
                    break;
                default:
                    error = $"暂不支持 {metadata.RgbBitCount}bpp 格式预览";
                    return false;
            }
        }

        if (bytesPerPixel == 1)
        {
            // 8bpp RGB data without a palette is unusual; show it as grayscale.
            layout = new UncompressedLayout(1, 0, 0, 0, 0, Luminance: true, LuminanceMask: 0xFF);
            return true;
        }

        layout = new UncompressedLayout(bytesPerPixel, redMask, greenMask, blueMask, alphaMask);
        return true;
    }

    private static byte ExtractChannel(uint value, uint mask)
    {
        if (mask == 0)
        {
            return 0;
        }

        var shift = BitOperations.TrailingZeroCount(mask);
        var max = mask >> shift;
        if (max == 0)
        {
            return 0;
        }

        var component = (value & mask) >> shift;
        return (byte)(((ulong)component * 255UL + (ulong)(max / 2)) / max);
    }

    private readonly record struct UncompressedLayout(
        int BytesPerPixel,
        uint RedMask,
        uint GreenMask,
        uint BlueMask,
        uint AlphaMask,
        bool Luminance = false,
        uint LuminanceMask = 0);
}
