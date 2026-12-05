using ChunithmAssetsTools.Core.Dds;
using ChunithmAssetsTools.Core.Patching;

namespace ChunithmAssetsTools.Core.Tests;

public class PatchServiceTests
{
    [Fact]
    public void ReplacesDdsAndCreatesBackup()
    {
        using var temp = new TempDirectory();
        var dds1 = TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565);
        var dds2 = TestAssets.CreateBc1Solid(8, 8, TestAssets.Blue565);
        var modified = TestAssets.CreateBc1Solid(8, 8, TestAssets.Green565);
        var source = temp.Combine("model.afb");
        File.WriteAllBytes(source, TestAssets.CreateAfb(dds1, dds2));
        var original = File.ReadAllBytes(source);
        var modifiedPath = temp.Combine("modified.dds");
        File.WriteAllBytes(modifiedPath, modified);

        var service = new DdsPatchService();
        var plan = service.CreatePlan(source, modifiedPath, 2);

        Assert.True(plan.CanApply);
        Assert.False(plan.RequiresForce);
        Assert.Equal(2, plan.Entries.Count);

        var result = service.Patch(plan, new DdsPatchOptions());

        Assert.Equal(2, result.Index);
        Assert.Equal(dds2.Length, result.OldLength);
        Assert.Equal(modified.Length, result.NewLength);
        Assert.False(result.Shrink);
        Assert.True(result.BackupCreated);
        Assert.Equal(original, File.ReadAllBytes(source + ".bak"));

        var patched = File.ReadAllBytes(source);
        var entries = EmbeddedDdsScanner.Scan(patched, isAfb: true);
        Assert.Equal(2, entries.Count);
        Assert.Equal(dds1, entries[0].CopyFrom(patched));
        Assert.Equal(modified, entries[1].CopyFrom(patched));
    }

    [Fact]
    public void ShrinkRequiresForceAndPreservesRemainingBytes()
    {
        using var temp = new TempDirectory();
        var target = TestAssets.CreateBc1Solid(64, 64, TestAssets.Red565);
        var other = TestAssets.CreateBc1Solid(4, 4, TestAssets.Blue565);
        var modified = TestAssets.CreateBc1Solid(32, 32, TestAssets.Green565);
        var source = temp.Combine("model.afb");
        File.WriteAllBytes(source, TestAssets.CreateAfb(target, other));
        var original = File.ReadAllBytes(source);
        var modifiedPath = temp.Combine("modified.dds");
        File.WriteAllBytes(modifiedPath, modified);

        var service = new DdsPatchService();
        var plan = service.CreatePlan(source, modifiedPath, 1);

        Assert.True(plan.CanApply);
        Assert.True(plan.RequiresForce);
        Assert.Equal(target.Length - modified.Length, plan.PreservedBytes);

        var exception = Assert.Throws<DdsPatchSizeMismatchException>(
            () => service.Patch(plan, new DdsPatchOptions()));
        Assert.True(exception.CanForce);
        Assert.Equal(original, File.ReadAllBytes(source));

        var result = service.Patch(plan, new DdsPatchOptions { ForceShrink = true });

        Assert.True(result.Shrink);
        Assert.Equal(target.Length, result.OldLength);
        Assert.Equal(modified.Length, result.NewLength);

        var patched = File.ReadAllBytes(source);
        var patchedEntry = EmbeddedDdsScanner.Scan(patched, isAfb: true)[0];
        var patchedData = patchedEntry.CopyFrom(patched);
        Assert.Equal(target.Length, patchedData.Length);
        Assert.Equal(modified, patchedData.AsSpan(0, modified.Length).ToArray());
        Assert.Equal(
            original.AsSpan(4 + modified.Length, target.Length - modified.Length).ToArray(),
            patchedData.AsSpan(modified.Length).ToArray());
    }

    [Fact]
    public void RejectsReplacementThatIsTooLarge()
    {
        using var temp = new TempDirectory();
        var source = temp.Combine("model.svo");
        File.WriteAllBytes(source, TestAssets.CreateSvo(TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565)));
        var modifiedPath = temp.Combine("big.dds");
        File.WriteAllBytes(modifiedPath, TestAssets.CreateBc1Solid(8, 8, TestAssets.Red565));

        var plan = new DdsPatchService().CreatePlan(source, modifiedPath, 1);

        Assert.False(plan.CanApply);
        Assert.Equal(DdsPatchErrorKind.DdsTooLarge, plan.ErrorKind);
    }

    [Fact]
    public void RejectsInvalidIndex()
    {
        using var temp = new TempDirectory();
        var source = temp.Combine("model.svo");
        File.WriteAllBytes(source, TestAssets.CreateSvo(TestAssets.CreateBc1Solid(4, 4, TestAssets.Red565)));
        var modifiedPath = temp.Combine("modified.dds");
        File.WriteAllBytes(modifiedPath, TestAssets.CreateBc1Solid(4, 4, TestAssets.Blue565));

        var plan = new DdsPatchService().CreatePlan(source, modifiedPath, 5);

        Assert.False(plan.CanApply);
        Assert.Equal(DdsPatchErrorKind.IndexOutOfRange, plan.ErrorKind);
        Assert.Contains("只包含 1 个", plan.Error);
    }
}
