namespace ChunithmAssetsTools.Core.Patching;

/// <summary>Options controlling a patch operation.</summary>
public sealed class DdsPatchOptions
{
    /// <summary>
    /// Allow replacing a DDS with a smaller one. The remaining bytes of the
    /// original texture are preserved; the CLI asks for confirmation for this.
    /// </summary>
    public bool ForceShrink { get; set; }

    /// <summary>Create a "&lt;source&gt;.bak" copy before writing (only if it does not exist).</summary>
    public bool CreateBackup { get; set; } = true;
}
