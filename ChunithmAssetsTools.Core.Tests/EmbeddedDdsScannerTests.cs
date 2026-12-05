using ChunithmAssetsTools.Core.Dds;

namespace ChunithmAssetsTools.Core.Tests;

public class EmbeddedDdsScannerTests
{
    [Fact]
    public void FindsTwoDdsInAfbAndStopsLastAtPof()
    {
        var first = TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565);
        var second = TestAssets.CreateBc1Solid(8, 8, TestAssets.Blue565);
        var afb = TestAssets.CreateAfb(first, second);

        var entries = EmbeddedDdsScanner.Scan(afb, isAfb: true);

        Assert.Equal(2, entries.Count);
        Assert.Equal(1, entries[0].Index);
        Assert.Equal(2, entries[1].Index);
        Assert.Equal(4, entries[0].Offset);
        Assert.Equal(first.Length, entries[0].Length);
        Assert.Equal(4 + first.Length, entries[1].Offset);
        Assert.Equal(second.Length, entries[1].Length);
        Assert.Equal(first, entries[0].CopyFrom(afb));
        Assert.Equal(second, entries[1].CopyFrom(afb));
        Assert.All(entries, e => Assert.True(e.HasMetadata));
    }

    [Fact]
    public void FindsTwoDdsInSvo()
    {
        var first = TestAssets.CreateBc1Solid(4, 4, TestAssets.Green565);
        var second = TestAssets.CreateBc1Solid(4, 4, TestAssets.White565);
        var svo = TestAssets.CreateSvo(first, second);

        var entries = EmbeddedDdsScanner.Scan(svo, isAfb: false);

        Assert.Equal(2, entries.Count);
        Assert.Equal(4, entries[0].Offset);
        Assert.Equal(first.Length, entries[0].Length);
        Assert.Equal(second.Length, entries[1].Length);
        Assert.Equal(svo.Length, entries[1].EndOffset);
        Assert.Equal(second, entries[1].CopyFrom(svo));
    }

    [Fact]
    public void IgnoresContainerWithoutDds()
    {
        var data = "AFB"u8.ToArray().Concat(new byte[64]).ToArray();
        var entries = EmbeddedDdsScanner.Scan(data, isAfb: true);
        Assert.Empty(entries);
    }

    [Fact]
    public void ReportsInvalidHeaderWhenMagicIsPresent()
    {
        var data = "DDS "u8.ToArray();
        var entries = EmbeddedDdsScanner.Scan(data, isAfb: false);

        Assert.Single(entries);
        Assert.False(entries[0].HasMetadata);
        Assert.NotNull(entries[0].ParseError);
    }
}
