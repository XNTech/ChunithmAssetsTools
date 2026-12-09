using System;
using Avalonia.Media.Fonts;

namespace ChunithmAssetsTools.Gui.Services;

/// <summary>
/// Registers the fonts shipped in Assets/Fonts so the application does not
/// depend on fonts installed on the host system.
/// </summary>
public sealed class GuiFontCollection : EmbeddedFontCollection
{
    public GuiFontCollection()
        : base(
            new Uri("fonts:ChunithmAssetsTools", UriKind.Absolute),
            new Uri("avares://ChunithmAssetsTools.Gui/Assets/Fonts", UriKind.Absolute))
    {
    }
}
