using Avalonia.Media;

namespace ChunithmAssetsTools.Gui.Models;

/// <summary>Geometry paths used by navigation and list decorations.</summary>
public static class AppIcons
{
    public static Geometry Extract { get; } = Geometry.Parse(
        "M20.54,5.23 L19.15,3.55 C18.88,3.21 18.47,3 18,3 H6 C5.53,3 5.12,3.21 4.84,3.55 L3.46,5.23 C3.17,5.57 3,6.02 3,6.5 V19 C3,20.1 3.9,21 5,21 H19 C20.1,21 21,20.1 21,19 V6.5 C21,6.02 20.83,5.57 20.54,5.23 Z M12,17.5 L6.5,12 H10 V9 H14 V12 H17.5 Z M5.12,5 L5.94,4 H18.05 L18.88,5 Z");

    public static Geometry Patch { get; } = Geometry.Parse(
        "M22.7,19 L13.6,9.9 C14.5,7.6 14,4.9 12.1,3 C10.1,1 7.1,0.6 4.7,1.7 L9,6 L6,9 L1.6,4.7 C0.4,7.1 0.9,10.1 2.9,12.1 C4.8,14 7.5,14.5 9.8,13.6 L18.9,22.7 C19.3,23.1 19.9,23.1 20.3,22.7 L22.6,20.4 C23.1,20 23.1,19.3 22.7,19 Z");

    public static Geometry Analyze { get; } = Geometry.Parse(
        "M5,9.2 H8 V19 H5 Z M10.6,5 H13.4 V19 H10.6 Z M16.2,13 H19 V19 H16.2 Z");

    public static Geometry About { get; } = Geometry.Parse(
        "M21,5 C19.9,5 18.7,5.2 17.6,5.6 C16.5,6 15.6,6.5 15,7 V19 C15.6,18.5 16.5,18 17.6,17.6 C18.7,17.2 19.9,17 21,17 Z M3,5 V17 C4.1,17 5.3,17.2 6.4,17.6 C7.5,18 8.4,18.5 9,19 V7 C8.4,6.5 7.5,6 6.4,5.6 C5.3,5.2 4.1,5 3,5 Z");

    public static Geometry Folder { get; } = Geometry.Parse(
        "M10,4 H4 C2.9,4 2,4.9 2,6 V18 C2,19.1 2.9,20 4,20 H20 C21.1,20 22,19.1 22,18 V8 C22,6.9 21.1,6 20,6 H12 Z");

    public static Geometry File { get; } = Geometry.Parse(
        "M6,2 H14 L20,8 V20 C20,21.1 19.1,22 18,22 H6 C4.9,22 4,21.1 4,20 V4 C4,2.9 4.9,2 6,2 Z M13,3.5 V9 H18.5 Z");

    public static Geometry Moon { get; } = Geometry.Parse(
        "M12.34,2.02 C6.59,1.82 2,6.42 2,12 C2,17.52 6.48,22 12,22 C15.71,22 18.93,19.98 20.66,16.99 C15.86,18.14 10.89,15.96 8.74,11.44 C7.23,8.31 8.29,4.57 11.05,2.66 C11.46,2.39 11.89,2.18 12.34,2.02 Z");

    public static Geometry Sun { get; } = Geometry.Parse(
        "M6.76,4.84 L4.96,3.05 L3.55,4.46 L5.34,6.25 Z M1,13 H4 V11 H1 Z M11,1 V4 H13 V1 Z M20.45,4.46 L19.04,3.05 L17.25,4.84 L18.66,6.25 Z M17.24,19.16 L19.04,20.95 L20.45,19.54 L18.66,17.75 Z M20,13 H23 V11 H20 Z M12,6 C8.69,6 6,8.69 6,12 C6,15.31 8.69,18 12,18 C15.31,18 18,15.31 18,12 C18,8.69 15.31,6 12,6 Z M11,23 H13 V20 H11 Z M3.55,19.54 L4.96,20.95 L6.75,19.16 L5.34,17.75 Z");
}
