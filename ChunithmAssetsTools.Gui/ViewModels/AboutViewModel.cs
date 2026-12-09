using ChunithmAssetsTools.Gui.Services;

namespace ChunithmAssetsTools.Gui.ViewModels;

public sealed class AboutViewModel : PageViewModelBase
{
    public override string Title => "关于";

    public override string Subtitle => "Chunithm Assets Tools · 跨平台 AFB / SVO 纹理工具箱";

    public string Version => AppInfo.Version;

    public string CoreVersion => AppInfo.CoreVersion;

    public string LogPath => AppLog.LogPath;

    public string ProjectUrl => "https://github.com/XNTech/ChunithmAssetsTools";

    public string ToolkitDescription =>
        "本工具用于提取、替换和统计 Chunithm 资源文件（.afb / .svo）中的 DDS 纹理。"
        + "GUI 与原有命令行工具共享同一套 DDS 解析与容器扫描逻辑，修补规则与输出行为保持一致。";

    public IReadOnlyList<string> Features { get; } =
    [
        "批量提取 .afb / .svo 内嵌的 DDS 纹理，支持文件夹与递归扫描",
        "把修改后的 DDS 安全写回容器，自动创建 .bak 备份并支持一键恢复",
        "按序号列出内嵌纹理的偏移、大小、编码、分辨率与 Mipmap",
        "内置 BC1 / BC2 / BC3 / BC4 / BC5 与常见未压缩格式预览",
        "批量分析 DDS 编码并导出 manifest.csv",
        "深色 / 浅色主题，支持拖放文件",
    ];

    public IReadOnlyList<string> SupportedFormats { get; } =
    [
        "BC1 (DXT1) / BC2 (DXT3) / BC3 (DXT5)",
        "BC4 (ATI1) / BC5 (ATI2)",
        "32bpp BGRA / RGBA、24bpp RGB、16bpp R5G6B5 / A1R5G5B5",
        "DX10 扩展头中的 BC1–BC5 与常用未压缩格式",
    ];

    public IReadOnlyList<string> CliExamples { get; } =
    [
        "DDSExtractor.exe  → 交互式提取，可输入文件夹或拖放文件",
        "DDSPatcher.exe \"model.afb\" \"modified.dds\" 2  → 修补第 2 个 DDS",
        "DDSAnalyzer.exe  → 扫描文件夹并生成 manifest.csv",
    ];
}
