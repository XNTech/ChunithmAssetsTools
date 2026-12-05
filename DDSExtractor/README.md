# DDSExtractor

Extract DDS images from `.afb` or `.svo` file(s).

从 `.afb` / `.svo` 文件中提取内嵌的 DDS 纹理。

## 使用

直接运行 `DDSExtractor.exe`，然后拖放或输入文件 / 文件夹路径。输入 `help` 查看以下命令：

- `SwitchMode`：切换文件 / 文件夹模式
- `ScanMode`：文件夹模式下切换递归扫描
- `SetPath`：设置输出目录
- `OutputMode`：不创建每个源文件独立的子文件夹
- `Patcher`：启动同目录下的 `DDSPatcher.exe`

## 与 GUI 的关系

CLI 的扫描与分段逻辑现在由 `ChunithmAssetsTools.Core` 提供，与 Avalonia GUI 的「提取 DDS」页面完全一致。详见仓库根目录 README。

> 分发 CLI 时，请把 `ChunithmAssetsTools.Core.dll` 与 `DDSExtractor.exe` 放在同一目录（使用 `dotnet publish` 会自动包含）。

GUI 还提供进度显示、预览、日志和拖放操作，推荐优先使用 GUI。
