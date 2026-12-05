using System.Buffers.Binary;
using System.Text;

namespace ChunithmAssetsTools.Core.Tests;

/// <summary>Builds small, deterministic DDS/AFB/SVO files for tests.</summary>
internal static class TestAssets
{
    public const ushort Red565 = 0xF800;
    public const ushort Green565 = 0x07E0;
    public const ushort Blue565 = 0x001F;
    public const ushort White565 = 0xFFFF;
    public const ushort Black565 = 0x0000;

    public static byte[] CreateBc1Solid(int width, int height, ushort color, uint mipCount = 1)
    {
        return CreateBc1(width, height, color, Black565, (_, _) => 0, mipCount);
    }

    public static byte[] CreateBc1(
        int width,
        int height,
        ushort color0,
        ushort color1,
        Func<int, int, int> indexSelector,
        uint mipCount = 1)
    {
        var blocksX = Math.Max(1, (width + 3) / 4);
        var blocksY = Math.Max(1, (height + 3) / 4);
        var payload = new byte[blocksX * blocksY * 8];

        for (var blockY = 0; blockY < blocksY; blockY++)
        {
            for (var blockX = 0; blockX < blocksX; blockX++)
            {
                var offset = (blockY * blocksX + blockX) * 8;
                BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(offset), color0);
                BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(offset + 2), color1);

                uint indices = 0;
                for (var pixel = 0; pixel < 16; pixel++)
                {
                    var x = blockX * 4 + (pixel % 4);
                    var y = blockY * 4 + (pixel / 4);
                    var index = indexSelector(x, y) & 0x3;
                    indices |= (uint)index << (pixel * 2);
                }

                BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(offset + 4), indices);
            }
        }

        return CreateCompressedDds(width, height, "DXT1", payload, mipCount);
    }

    public static byte[] CreateBc3Solid(int width, int height, ushort color, byte alpha, uint mipCount = 1)
    {
        var blocksX = Math.Max(1, (width + 3) / 4);
        var blocksY = Math.Max(1, (height + 3) / 4);
        var payload = new byte[blocksX * blocksY * 16];

        for (var blockY = 0; blockY < blocksY; blockY++)
        {
            for (var blockX = 0; blockX < blocksX; blockX++)
            {
                var offset = (blockY * blocksX + blockX) * 16;
                payload[offset] = alpha;
                payload[offset + 1] = alpha; // equal endpoints -> index 0 maps to alpha

                BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(offset + 8), color);
                BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(offset + 10), Black565);
                // indices at offset + 12 are zero -> color0
            }
        }

        return CreateCompressedDds(width, height, "DXT5", payload, mipCount);
    }

    public static byte[] CreateBc2Solid(int width, int height, ushort color, byte alpha, uint mipCount = 1)
    {
        var blocksX = Math.Max(1, (width + 3) / 4);
        var blocksY = Math.Max(1, (height + 3) / 4);
        var payload = new byte[blocksX * blocksY * 16];
        var nibble = (byte)(alpha / 17);

        for (var blockY = 0; blockY < blocksY; blockY++)
        {
            for (var blockX = 0; blockX < blocksX; blockX++)
            {
                var offset = (blockY * blocksX + blockX) * 16;
                for (var i = 0; i < 8; i++)
                {
                    payload[offset + i] = (byte)(nibble | (nibble << 4));
                }

                BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(offset + 8), color);
                BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(offset + 10), Black565);
            }
        }

        return CreateCompressedDds(width, height, "DXT3", payload, mipCount);
    }

    public static byte[] CreateBgraDds(
        int width,
        int height,
        Func<int, int, (byte B, byte G, byte R, byte A)> pixelSelector)
    {
        var payload = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var (b, g, r, a) = pixelSelector(x, y);
                var offset = (y * width + x) * 4;
                payload[offset] = b;
                payload[offset + 1] = g;
                payload[offset + 2] = r;
                payload[offset + 3] = a;
            }
        }

        return CreateDds(
            width,
            height,
            flags: DdsFlagsPitch,
            payload: payload,
            pitchOrLinearSize: (uint)(width * 4),
            pfFlags: 0x41, // DDPF_RGB | DDPF_ALPHAPIXELS
            fourCcText: string.Empty,
            bitCount: 32,
            rMask: 0x00FF0000,
            gMask: 0x0000FF00,
            bMask: 0x000000FF,
            aMask: 0xFF000000);
    }

    public static byte[] CreateRgb24Dds(
        int width,
        int height,
        Func<int, int, (byte B, byte G, byte R)> pixelSelector)
    {
        var payload = new byte[width * height * 3];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var (b, g, r) = pixelSelector(x, y);
                var offset = (y * width + x) * 3;
                payload[offset] = b;
                payload[offset + 1] = g;
                payload[offset + 2] = r;
            }
        }

        return CreateDds(
            width,
            height,
            flags: DdsFlagsPitch,
            payload: payload,
            pitchOrLinearSize: (uint)(width * 3),
            pfFlags: 0x40, // DDPF_RGB
            fourCcText: string.Empty,
            bitCount: 24,
            rMask: 0x00FF0000,
            gMask: 0x0000FF00,
            bMask: 0x000000FF);
    }

    public static byte[] CreateCompressedDds(
        int width,
        int height,
        string fourCc,
        byte[] payload,
        uint mipCount = 1)
    {
        return CreateDds(
            width,
            height,
            flags: DdsFlagsLinearSize,
            payload: payload,
            pitchOrLinearSize: (uint)payload.Length,
            pfFlags: 0x4, // DDPF_FOURCC
            fourCcText: fourCc,
            bitCount: 0,
            mipCount: mipCount);
    }

    /// <summary>Builds a DDS with a DDS_HEADER_DXT10 extension header.</summary>
    public static byte[] CreateDx10Dds(
        int width,
        int height,
        uint dxgiFormat,
        byte[] pixelPayload,
        uint mipCount = 1)
    {
        var dx10Header = new byte[20];
        BinaryPrimitives.WriteUInt32LittleEndian(dx10Header.AsSpan(0), dxgiFormat);
        BinaryPrimitives.WriteUInt32LittleEndian(dx10Header.AsSpan(4), 3); // D3D10_RESOURCE_DIMENSION_TEXTURE2D
        BinaryPrimitives.WriteUInt32LittleEndian(dx10Header.AsSpan(8), 0);
        BinaryPrimitives.WriteUInt32LittleEndian(dx10Header.AsSpan(12), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(dx10Header.AsSpan(16), 0);

        var payload = new byte[dx10Header.Length + pixelPayload.Length];
        dx10Header.CopyTo(payload, 0);
        pixelPayload.CopyTo(payload, dx10Header.Length);

        return CreateCompressedDds(width, height, "DX10", payload, mipCount);
    }

    private const uint DdsFlagsLinearSize =
        0x1 | 0x2 | 0x4 | 0x1000 | 0x20000 | 0x80000;

    private const uint DdsFlagsPitch =
        0x1 | 0x2 | 0x4 | 0x8 | 0x1000;

    public static byte[] CreateDds(
        int width,
        int height,
        uint flags,
        byte[] payload,
        uint pitchOrLinearSize,
        uint pfFlags,
        string fourCcText,
        uint bitCount,
        uint rMask = 0,
        uint gMask = 0,
        uint bMask = 0,
        uint aMask = 0,
        uint mipCount = 1)
    {
        var header = new byte[128];
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(0), 0x20534444);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), 124);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8), flags);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(12), (uint)height);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(16), (uint)width);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(20), pitchOrLinearSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(28), mipCount);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(76), 32);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(80), pfFlags);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(84), FourCcToUInt(fourCcText));
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(88), bitCount);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(92), rMask);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(96), gMask);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(100), bMask);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(104), aMask);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(108), 0x1000);

        var result = new byte[header.Length + payload.Length];
        header.CopyTo(result, 0);
        payload.CopyTo(result, header.Length);
        return result;
    }

    public static uint FourCcToUInt(string text)
    {
        var bytes = new byte[4];
        Encoding.ASCII.GetBytes(text.PadRight(4).AsSpan(0, 4), bytes);
        return BinaryPrimitives.ReadUInt32LittleEndian(bytes);
    }

    /// <summary>Builds an AFB: magic prefix, concatenated DDS files, "POF", footer.</summary>
    public static byte[] CreateAfb(params byte[][] ddsFiles)
    {
        using var stream = new MemoryStream();
        stream.Write("AFB\0"u8);
        foreach (var dds in ddsFiles)
        {
            stream.Write(dds);
        }

        stream.Write("POF"u8);
        for (var i = 0; i < 16; i++)
        {
            stream.WriteByte(0xCC);
        }

        return stream.ToArray();
    }

    /// <summary>Builds an SVO: magic prefix followed by concatenated DDS files.</summary>
    public static byte[] CreateSvo(params byte[][] ddsFiles)
    {
        using var stream = new MemoryStream();
        stream.Write("SVO\0"u8);
        foreach (var dds in ddsFiles)
        {
            stream.Write(dds);
        }

        return stream.ToArray();
    }
}

internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "ChunithmAssetsToolsTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string Combine(params string[] parts)
    {
        var all = new string[parts.Length + 1];
        all[0] = Path;
        parts.CopyTo(all, 1);
        return System.IO.Path.Combine(all);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch
        {
            // Best effort cleanup.
        }
    }
}
