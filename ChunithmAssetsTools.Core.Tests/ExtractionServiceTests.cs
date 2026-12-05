using ChunithmAssetsTools.Core.Extraction;

namespace ChunithmAssetsTools.Core.Tests;

public class ExtractionServiceTests
{
    [Fact]
    public void ExtractsIntoPerSourceFolderByDefault()
    {
        using var temp = new TempDirectory();
        var first = TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565);
        var second = TestAssets.CreateBc1Solid(8, 8, TestAssets.Blue565);
        var source = temp.Combine("model.afb");
        File.WriteAllBytes(source, TestAssets.CreateAfb(first, second));

        var result = new DdsExtractionService().Extract(
            [source],
            new DdsExtractionOptions());

        Assert.Empty(result.InputErrors);
        Assert.Single(result.Files);
        Assert.True(result.Files[0].Success);
        Assert.Equal(2, result.TotalDds);
        Assert.Equal(2, result.ExtractedFiles.Count());

        var outputDirectory = Path.Combine(temp.Path, "model_extracted");
        Assert.Equal(outputDirectory, result.Files[0].OutputDirectory);
        var output1 = Path.Combine(outputDirectory, "model_1.dds");
        var output2 = Path.Combine(outputDirectory, "model_2.dds");
        Assert.True(File.Exists(output1));
        Assert.True(File.Exists(output2));
        Assert.Equal(first, File.ReadAllBytes(output1));
        Assert.Equal(second, File.ReadAllBytes(output2));
    }

    [Fact]
    public void FlattensOutputWhenRequested()
    {
        using var temp = new TempDirectory();
        var source = temp.Combine("model.svo");
        File.WriteAllBytes(source, TestAssets.CreateSvo(TestAssets.CreateBc1Solid(4, 4, TestAssets.Green565)));
        var output = temp.Combine("out");

        var result = new DdsExtractionService().Extract(
            [source],
            new DdsExtractionOptions { OutputDirectory = output, FlattenOutput = true });

        Assert.True(result.Files[0].Success);
        Assert.True(File.Exists(Path.Combine(output, "model_1.dds")));
    }

    [Fact]
    public void RecursiveFolderDiscoveryWorks()
    {
        using var temp = new TempDirectory();
        var nested = temp.Combine("nested");
        Directory.CreateDirectory(nested);
        File.WriteAllBytes(temp.Combine("a.afb"), TestAssets.CreateAfb(TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565)));
        File.WriteAllBytes(Path.Combine(nested, "b.svo"), TestAssets.CreateSvo(TestAssets.CreateBc1Solid(4, 4, TestAssets.Blue565)));

        var service = new DdsExtractionService();

        var topOnly = service.Extract([temp.Path], new DdsExtractionOptions { Recursive = false });
        var recursive = service.Extract([temp.Path], new DdsExtractionOptions { Recursive = true });

        Assert.Equal(1, topOnly.TotalFiles);
        Assert.Equal(2, recursive.TotalFiles);
        Assert.Equal(2, recursive.TotalDds);
    }

    [Fact]
    public void SkipsExistingFilesWhenOverwriteIsDisabled()
    {
        using var temp = new TempDirectory();
        var source = temp.Combine("model.afb");
        File.WriteAllBytes(source, TestAssets.CreateAfb(TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565)));
        var output = temp.Combine("out");
        Directory.CreateDirectory(output);
        var existing = Path.Combine(output, "model_1.dds");
        File.WriteAllBytes(existing, [1, 2, 3]);

        var result = new DdsExtractionService().Extract(
            [source],
            new DdsExtractionOptions
            {
                OutputDirectory = output,
                FlattenOutput = true,
                OverwriteExisting = false,
            });

        Assert.Equal(1, result.SkippedFiles);
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(existing));
    }

    [Fact]
    public void ReportsMissingSource()
    {
        using var temp = new TempDirectory();
        var result = new DdsExtractionService().Extract(
            [temp.Combine("missing.afb")],
            new DdsExtractionOptions());

        Assert.Empty(result.Files);
        Assert.Single(result.InputErrors);
        Assert.Contains("不存在", result.InputErrors[0]);
    }
}
