# DDSAnalyzer

Analyze DDS image encoding types and export a CSV manifest.

分析 DDS 图像的编码格式、分辨率、Mipmap 和文件大小，并输出 `manifest.csv`。

## 使用

直接运行 `DDSAnalyzer.exe`，输入要分析的文件夹路径。程序会递归扫描所有 `.dds` 文件，并在该文件夹下生成 `manifest.csv`。

CSV 列：

- 相对路径
- 编码方式
- 分辨率
- Mipmap 级别
- 大小（字节）

## 与 GUI 的关系

分析逻辑与 CSV 写入由 `ChunithmAssetsTools.Core` 提供，与 Avalonia GUI 的「分析编码」页面完全一致。GUI 额外提供统计卡片、编码分布、筛选和纹理预览。

> 分发 CLI 时，请把 `ChunithmAssetsTools.Core.dll` 与 `DDSAnalyzer.exe` 放在同一目录（使用 `dotnet publish` 会自动包含）。
