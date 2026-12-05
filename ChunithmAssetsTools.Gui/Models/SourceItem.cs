using Avalonia.Media;

namespace ChunithmAssetsTools.Gui.Models;

/// <summary>A source file or folder added to the extraction queue.</summary>
public sealed class SourceItem
{
    public required string Path { get; init; }

    public required bool IsDirectory { get; init; }

    public string Name
    {
        get
        {
            var trimmed = Path.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
            var name = System.IO.Path.GetFileName(trimmed);
            return string.IsNullOrWhiteSpace(name) ? Path : name;
        }
    }

    public string TypeText => IsDirectory ? "文件夹" : System.IO.Path.GetExtension(Path).TrimStart('.').ToUpperInvariant();

    public Geometry Icon => IsDirectory ? AppIcons.Folder : AppIcons.File;

    public override string ToString() => Path;
}
