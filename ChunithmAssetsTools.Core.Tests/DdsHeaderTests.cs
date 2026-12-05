using ChunithmAssetsTools.Core.Dds;

namespace ChunithmAssetsTools.Core.Tests;

public class DdsHeaderTests
{
    [Fact]
    public void ParsesBc1Header()
    {
        var dds = TestAssets.CreateBc1Solid(64, 32, TestAssets.Red565, mipCount: 4);

        var metadata = DdsFileMetadata.Parse(dds);

        Assert.Equal(64u, metadata.Width);
        Assert.Equal(32u, metadata.Height);
        Assert.Equal(4u, metadata.MipMapCount);
        Assert.Equal(4, metadata.MipLevels);
        Assert.Equal("BC1 (DXT1)", metadata.Encoding);
        Assert.Equal(128, metadata.HeaderSize);
        Assert.True(metadata.IsCompressed);
        Assert.Equal("64x32", metadata.Resolution);
    }

    [Fact]
    public void ParsesUncompressedBgraHeader()
    {
        var dds = TestAssets.CreateBgraDds(2, 2, (_, _) => (0, 0, 255, 255));

        var metadata = DdsFileMetadata.Parse(dds);

        Assert.Equal("32bpp RGBA (BGRA)", metadata.Encoding);
        Assert.False(metadata.IsCompressed);
        Assert.True(metadata.IsRgb);
        Assert.Equal(1u, metadata.MipMapCount);
    }

    [Fact]
    public void RejectsInvalidMagic()
    {
        var data = new byte[128];
        Assert.False(DdsFileMetadata.TryParse(data, out _, out var error));
        Assert.Equal("无效的 DDS 文件格式", error);
    }

    [Fact]
    public void RejectsTruncatedHeader()
    {
        var data = "DDS "u8.ToArray();
        Assert.False(DdsFileMetadata.TryParse(data, out _, out var error));
        Assert.Contains("DDS 头不完整", error);
    }

    [Fact]
    public void ParsesDx10Header()
    {
        var bc1 = TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565);
        var dx10 = TestAssets.CreateDx10Dds(4, 4, 71, bc1.AsSpan(128).ToArray());

        var metadata = DdsFileMetadata.Parse(dx10);

        Assert.True(metadata.HasDx10Header);
        Assert.Equal(148, metadata.HeaderSize);
        Assert.Equal(71u, metadata.DxgiFormat);
        Assert.Equal("BC1_UNORM", metadata.Encoding);
        Assert.True(metadata.IsCompressed);
    }
}
