using Avalonia.Media;
using ChunithmAssetsTools.Gui.ViewModels;

namespace ChunithmAssetsTools.Gui.Models;

/// <summary>An entry in the left navigation rail.</summary>
public sealed class NavigationItem
{
    public NavigationItem(PageViewModelBase page, Geometry icon)
    {
        Page = page;
        Icon = icon;
    }

    public PageViewModelBase Page { get; }

    public Geometry Icon { get; }

    public string Title => Page.Title;

    public string Subtitle => Page.Subtitle;
}
