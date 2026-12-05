using System.Text;
using ChunithmAssetsTools.Core.Analysis;

namespace ChunithmAssetsTools.Core.Tests;

public class AnalysisServiceTests
{
    [Fact]
    public void AnalyzesRecursivelyAndWritesCsv()
    {
        using var temp = new TempDirectory();
        var nested = temp.Combine("nested");
        Directory.CreateDirectory(nested);
        File.WriteAllBytes(temp.Combine("a.dds"), TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565));
        File.WriteAllBytes(Path.Combine(nested, "b.dds"), TestAssets.CreateBgraDds(2, 2, (_, _) => (0, 0, 255, 255)));
        File.WriteAllText(temp.Combine("bad.dds"), "not a dds");

        var service = new DdsAnalysisService();
        var result = service.Analyze(temp.Path, recursive: true);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(2, result.SuccessCount);
        Assert.Equal(1, result.ErrorCount);
        Assert.Contains(result.Records, r => r.RelativePath == "a.dds" && r.Encoding == "BC1 (DXT1)");
        Assert.Contains(result.Records, r => r.RelativePath == Path.Combine("nested", "b.dds") && r.Encoding.Contains("BGRA"));
        Assert.Contains(result.Records, r => r.IsError && r.Encoding.StartsWith("错误:"));

        var csv = DdsCsvWriter.Build(result.Records);
        Assert.StartsWith(DdsCsvWriter.Header, csv);
        Assert.Contains("\"a.dds\"", csv);
        Assert.Contains("\"BC1 (DXT1)\"", csv);
        Assert.Contains("\"4x4\"", csv);

        var csvPath = temp.Combine("manifest.csv");
        DdsCsvWriter.Write(csvPath, result.Records);
        var bytes = File.ReadAllBytes(csvPath);
        Assert.True(bytes.Length > 3);
        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);
        Assert.Contains("相对路径", Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public void NonRecursiveAnalysisOnlyFindsTopLevel()
    {
        using var temp = new TempDirectory();
        var nested = temp.Combine("nested");
        Directory.CreateDirectory(nested);
        File.WriteAllBytes(temp.Combine("a.dds"), TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565));
        File.WriteAllBytes(Path.Combine(nested, "b.dds"), TestAssets.CreateBc1Solid(4, 4, TestAssets.Blue565));

        var result = new DdsAnalysisService().Analyze(temp.Path, recursive: false);

        Assert.Single(result.Records);
        Assert.Equal("a.dds", result.Records[0].RelativePath);
    }

    [Fact]
    public void EmptyFolderProducesEmptyResult()
    {
        using var temp = new TempDirectory();
        var result = new DdsAnalysisService().Analyze(temp.Path, recursive: true);
        Assert.Empty(result.Records);
    }
}
