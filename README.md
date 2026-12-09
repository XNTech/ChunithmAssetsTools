# ChunithmAssetsTools

用于查看和修改 Chunithm 资源文件（`.afb` / `.svo`）中内嵌 DDS 纹理的小工具集。
项目现在包含一个跨平台的 **Avalonia GUI**，以及三个仍然可用的命令行工具。

![提取页面](docs/screenshot-extract.png)

## 功能

- **提取 DDS**：从 `.afb` / `.svo` 中批量提取内嵌纹理，支持文件、文件夹、递归扫描和自定义输出目录。
- **修补 DDS**：把修改后的 DDS 按序号写回原容器；自动检查大小、创建 `.bak` 备份，并支持一键恢复备份。
- **分析编码**：批量解析 DDS 的编码格式、分辨率、Mipmap 和文件大小，导出与 CLI 一致的 `manifest.csv`。
- **纹理预览**：内置软件解码器，预览 BC1 / BC2 / BC3 / BC4 / BC5 及常见未压缩格式。
- **安全操作**：缩小修补会二次确认，并保留原 DDS 尾部字节；默认不会覆盖已有备份。
- **现代界面**：深色 / 浅色主题、拖放文件、进度显示、活动日志，支持 Windows / Linux / macOS。

| 修补 DDS | 分析编码 |
| --- | --- |
| ![修补页面](docs/screenshot-patch.png) | ![分析页面](docs/screenshot-analyze.png) |

## 快速开始

### 环境要求

- [.NET 8 SDK](https://dotnet.microsoft.com/download)（构建与运行）
- Windows / Linux / macOS 桌面环境
- 首次还原 NuGet 包时需要网络

### 构建

```bash
dotnet build ChunithmAssetsTools.sln -c Release
```

### 启动 GUI

```bash
dotnet run --project ChunithmAssetsTools.Gui -c Release
```

Windows 下也可以直接运行：

```text
ChunithmAssetsTools.Gui\bin\Release\net8.0\ChunithmAssetsTools.Gui.exe
```

发布为独立目录（以 Windows x64 为例）：

```bash
dotnet publish ChunithmAssetsTools.Gui -c Release -r win-x64 --self-contained false -o publish/win-x64
```

Linux / macOS 可将 RID 换成 `linux-x64`、`osx-x64` 或 `osx-arm64`。

### 启动参数

GUI 支持从命令行直接打开文件或指定工作模式：

```text
ChunithmAssetsTools.Gui.exe "model.afb"                          # 添加到提取页
ChunithmAssetsTools.Gui.exe "C:\assets\folder"                   # 添加到提取页
ChunithmAssetsTools.Gui.exe --patch "model.afb" "modified.dds"   # 打开修补页并加载
ChunithmAssetsTools.Gui.exe --analyze "C:\dds_folder"            # 打开分析页并开始分析
ChunithmAssetsTools.Gui.exe --extract "a.afb" "C:\assets"        # 显式指定提取源
```

同时传入一个 `.afb` / `.svo` 和一个 `.dds` 时，会自动进入修补页并选中大小或编码最匹配的 DDS。

## GUI 使用

### 提取 DDS

1. 点击「添加文件」/「添加文件夹」，或把 `.afb`、`.svo`、文件夹直接拖进窗口。
2. 按需勾选「递归扫描子目录」「覆盖已存在的 DDS」「完成后打开输出目录」。
3. 默认输出到源文件旁的 `<文件名>_extracted` 文件夹；也可以指定自定义输出目录，并选择是否合并到同一目录。
4. 点击「开始提取」。完成后可在下方选择任意 DDS 预览，并打开输出目录。

### 修补 DDS

1. 选择源 `.afb` / `.svo`，或直接拖入容器和修改后的 `.dds`。
2. 在「内嵌 DDS」列表中选择要替换的序号（例如第 2 个）。
3. 选择修改后的 DDS。界面会显示原 / 新大小对比：
   - 大小一致：可以安全修补；
   - 新文件更小：需要确认，修补后只覆盖前 N 字节，保留原尾部；
   - 新文件更大：拒绝修补。
4. 点击「执行修补」。默认先创建 `<源文件>.bak`，成功后可随时点击「从备份恢复」。

### 分析编码

1. 选择包含 `.dds` 的文件夹，勾选是否递归扫描。
2. 点击「开始分析」。完成后会显示文件总数、成功 / 失败数量、编码种类以及编码分布。
3. 自动在扫描目录生成 `manifest.csv`；也可以点击「导出 CSV」另存到其他位置。
4. 点击结果行可预览该 DDS，使用筛选框按路径、编码或分辨率过滤。

## 命令行工具

CLI 保留原有交互方式，同时与 GUI 共享 `ChunithmAssetsTools.Core` 的 DDS 解析与容器扫描实现，修补规则与输出行为保持一致。

### DDSExtractor

从 `.afb` / `.svo` 提取 DDS：

```text
DDSExtractor.exe
```

常用命令：

- 直接拖放或输入 `.afb` / `.svo` 文件路径（支持多个）。
- `SwitchMode`：切换文件 / 文件夹模式。
- `ScanMode`：文件夹模式下切换递归扫描。
- `SetPath`：设置输出目录。
- `OutputMode`：切换是否创建每个源文件独立的子文件夹。
- `Patcher`：启动同目录下的 `DDSPatcher.exe`。

### DDSPatcher

把修改后的 DDS 写回容器：

```text
DDSPatcher.exe "model.afb" "modified.dds" 2
```

第 3 个参数是 DDS 序号（从 1 开始）。也支持交互模式；修补前会创建 `.bak` 备份。

### DDSAnalyzer

扫描文件夹并生成 `manifest.csv`：

```text
DDSAnalyzer.exe
```

CSV 列为：相对路径、编码方式、分辨率、Mipmap 级别、大小（字节）。

## 项目结构

```text
ChunithmAssetsTools.Core/       共享核心库
  Dds/                          DDS 头解析、AFB/SVO 扫描、预览解码器
  Extraction/                   提取服务
  Patching/                     修补服务与校验
  Analysis/                     批量分析与 CSV 输出
ChunithmAssetsTools.Gui/        Avalonia 12 GUI（MVVM）
ChunithmAssetsTools.Core.Tests/ xUnit 核心测试
DDSExtractor/                   提取 CLI（Visual Basic）
DDSPatcher/                     修补 CLI（Visual Basic）
DDSAnalyzer/                    分析 CLI（C#）
```

GUI 与 CLI 都引用同一个 Core，格式解析和容器扫描不会出现两套实现。

## 开发与测试

```bash
dotnet test ChunithmAssetsTools.Core.Tests -c Release
```

核心测试覆盖：

- DDS 头 / DX10 扩展头解析
- AFB / SVO 多纹理扫描与 POF 终止
- 提取输出、递归扫描、跳过已存在文件
- 同大小 / 缩小 / 超大修补、备份与尾部保留
- DDS 分析、CSV 格式与 BOM
- BC1 / BC2 / BC3 / BC4 / BC5、DX10 及未压缩格式预览解码

## 字体

GUI 内置以下字体：

| 字体 | 用途 | 上游仓库 | 许可证 |
| --- | --- | --- | --- |
| Inter | 拉丁主字体 | [rsms/inter](https://github.com/rsms/inter) | OFL-1.1 |
| Cascadia Mono | 日志时间、路径、偏移量等等宽文本 | [microsoft/cascadia-code](https://github.com/microsoft/cascadia-code) | OFL-1.1 |
| Noto Sans CJK SC | 中文及其他 CJK 字符 | [notofonts/noto-cjk](https://github.com/notofonts/noto-cjk) | OFL-1.1 |

字体文件位于 `ChunithmAssetsTools.Gui/Assets/Fonts/`，通过 `EmbeddedFontCollection` 加载；`Inter` 由 `Avalonia.Fonts.Inter` NuGet 包提供。
旧版本依赖系统 `Cascadia Mono` / `Consolas` / `Menlo`，在缺少这些字体的 Linux 系统上可能崩溃，现已修复。

## 实现说明

- `.afb` / `.svo` 没有为每个 DDS 保存显式长度。扫描逻辑沿用原 CLI：以下一个 `DDS ` 魔数作为分界；AFB 的最后一个 DDS 以 `POF` 标记结束。
- 修补采用原地覆盖，不会改变容器总长度；缩小修补只在用户确认后执行，并保留原 DDS 尾部字节。
- 预览解码器为纯软件实现，不依赖 DirectX / 显卡，因此可以在 Linux / macOS 上使用。
- BC6H / BC7 暂不支持预览，但仍可正常提取和修补。

## 已知限制

- AFB / SVO 的具体结构仍按原工具的“魔数扫描”方式处理；如果资源格式与预期不同，建议先备份原文件。
- 预览只解码顶层 Mipmap。
- GUI 的界面文字目前以简体中文为主。

## 致谢

- 原 CLI 工具与格式逻辑：ChilorXN
- GUI：Avalonia UI 12 + CommunityToolkit.Mvvm
- 界面图标几何来自 Material Design Icons（Apache 2.0）
- 本项目仅用于学习与资源修改，请遵守相关游戏与平台的使用条款。

## License

MIT，详见 [LICENSE](LICENSE)。
