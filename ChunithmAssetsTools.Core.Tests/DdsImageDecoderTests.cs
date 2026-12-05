using ChunithmAssetsTools.Core.Dds;

namespace ChunithmAssetsTools.Core.Tests;

public class DdsImageDecoderTests
{
    [Fact]
    public void DecodesSolidBc1()
    {
        var dds = TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565);

        var result = DdsImageDecoder.Decode(dds);

        Assert.True(result.Success);
        var image = result.Image!;
        Assert.Equal(4, image.Width);
        Assert.Equal(4, image.Height);
        for (var i = 0; i < 16; i++)
        {
            Assert.Equal(0, image.Bgra32[i * 4]);       // B
            Assert.Equal(0, image.Bgra32[i * 4 + 1]);   // G
            Assert.Equal(255, image.Bgra32[i * 4 + 2]); // R
            Assert.Equal(255, image.Bgra32[i * 4 + 3]); // A
        }
    }

    [Fact]
    public void DecodesBc1TransparentPixels()
    {
        var dds = TestAssets.CreateBc1(
            4,
            4,
            TestAssets.Black565,
            TestAssets.White565,
            (x, y) => x == 0 && y == 0 ? 3 : 0);

        var result = DdsImageDecoder.Decode(dds);

        Assert.True(result.Success);
        var image = result.Image!;
        Assert.Equal(0, image.Bgra32[0]);
        Assert.Equal(0, image.Bgra32[1]);
        Assert.Equal(0, image.Bgra32[2]);
        Assert.Equal(0, image.Bgra32[3]);
        Assert.Equal(0, image.Bgra32[4]);   // black opaque neighbor
        Assert.Equal(255, image.Bgra32[7]);
    }

    [Fact]
    public void DecodesBc3Alpha()
    {
        var dds = TestAssets.CreateBc3Solid(4, 4, TestAssets.Red565, 128);

        var result = DdsImageDecoder.Decode(dds);

        Assert.True(result.Success);
        var image = result.Image!;
        for (var i = 0; i < 16; i++)
        {
            Assert.Equal(128, image.Bgra32[i * 4 + 3]);
            Assert.Equal(255, image.Bgra32[i * 4 + 2]);
        }
    }

    [Fact]
    public void DecodesBc2AlphaNibbles()
    {
        var dds = TestAssets.CreateBc2Solid(4, 4, TestAssets.Red565, 136);

        var result = DdsImageDecoder.Decode(dds);

        Assert.True(result.Success);
        var image = result.Image!;
        for (var i = 0; i < 16; i++)
        {
            Assert.Equal(136, image.Bgra32[i * 4 + 3]);
            Assert.Equal(255, image.Bgra32[i * 4 + 2]);
        }
    }

    [Fact]
    public void DecodesUncompressedBgra()
    {
        var dds = TestAssets.CreateBgraDds(2, 2, (x, y) => ((byte)(x * 100), (byte)(y * 100), 50, 200));

        var result = DdsImageDecoder.Decode(dds);

        Assert.True(result.Success);
        var image = result.Image!;
        var offset = (1 * 2 + 1) * 4;
        Assert.Equal(100, image.Bgra32[offset]);
        Assert.Equal(100, image.Bgra32[offset + 1]);
        Assert.Equal(50, image.Bgra32[offset + 2]);
        Assert.Equal(200, image.Bgra32[offset + 3]);
    }

    [Fact]
    public void DecodesUncompressedRgb24()
    {
        var dds = TestAssets.CreateRgb24Dds(2, 1, (x, _) => ((byte)(x * 40), 90, 200));

        var result = DdsImageDecoder.Decode(dds);

        Assert.True(result.Success);
        var image = result.Image!;
        Assert.Equal(40, image.Bgra32[4]);
        Assert.Equal(90, image.Bgra32[5]);
        Assert.Equal(200, image.Bgra32[6]);
        Assert.Equal(255, image.Bgra32[7]);
    }

    [Fact]
    public void DecodesWithOffsetOverload()
    {
        var dds = TestAssets.CreateBc1Solid(4, 4, TestAssets.Blue565);
        var buffer = new byte[dds.Length + 17];
        dds.CopyTo(buffer, 17);

        var result = DdsImageDecoder.Decode(buffer, 17, dds.Length);

        Assert.True(result.Success);
        Assert.Equal(255, result.Image!.Bgra32[0]);
    }

    [Fact]
    public void DecodesDx10Bc1()
    {
        var bc1 = TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565);
        var dds = TestAssets.CreateDx10Dds(4, 4, 71, bc1.AsSpan(128).ToArray());

        var result = DdsImageDecoder.Decode(dds);

        Assert.True(result.Success);
        Assert.Equal(255, result.Image!.Bgra32[2]);
    }

    [Fact]
    public void DecodesDx10Bc4AsGrayscale()
    {
        var block = new byte[8];
        block[0] = 128;
        block[1] = 128;
        var dds = TestAssets.CreateDx10Dds(4, 4, 80, block);

        var result = DdsImageDecoder.Decode(dds);

        Assert.True(result.Success);
        var image = result.Image!;
        Assert.Equal(128, image.Bgra32[0]);
        Assert.Equal(128, image.Bgra32[1]);
        Assert.Equal(128, image.Bgra32[2]);
        Assert.Equal(255, image.Bgra32[3]);
    }

    [Fact]
    public void DecodesDx10Bc5()
    {
        var block = new byte[16];
        block[0] = 200;
        block[1] = 200;
        block[8] = 100;
        block[9] = 100;
        var dds = TestAssets.CreateDx10Dds(4, 4, 83, block);

        var result = DdsImageDecoder.Decode(dds);

        Assert.True(result.Success);
        var image = result.Image!;
        Assert.Equal(0, image.Bgra32[0]);
        Assert.Equal(100, image.Bgra32[1]);
        Assert.Equal(200, image.Bgra32[2]);
    }

    [Fact]
    public void DecodesDx10UncompressedBgra()
    {
        var dds = TestAssets.CreateBgraDds(2, 2, (x, y) => (10, 20, 30, 255));
        var pixelPayload = dds.AsSpan(128).ToArray();
        var dx10 = TestAssets.CreateDx10Dds(2, 2, 87, pixelPayload);

        var result = DdsImageDecoder.Decode(dx10);

        Assert.True(result.Success);
        var image = result.Image!;
        Assert.Equal(10, image.Bgra32[0]);
        Assert.Equal(20, image.Bgra32[1]);
        Assert.Equal(30, image.Bgra32[2]);
    }

    [Fact]
    public void ReportsUnsupportedBc7()
    {
        var dds = TestAssets.CreateDx10Dds(4, 4, 98, new byte[16]);

        var result = DdsImageDecoder.Decode(dds);

        Assert.False(result.Success);
        Assert.Contains("暂不支持预览", result.Error);
    }
}
