# DDSPatcher

Patch a modified DDS image back into the original `.afb` or `.svo` file(s).

将修改后的 DDS 图像重新写回 `.afb` / `.svo` 文件。

## 命令行用法

```text
DDSPatcher.exe "源文件.afb" "修改后的.dds" 2
```

第 3 个参数是 DDS 序号（从 1 开始）。也可以直接运行 `DDSPatcher.exe` 使用交互模式。

- 默认创建 `<源文件>.bak` 备份
- 新 DDS 更小时需要二次确认（交互模式）或使用自动修补模式
- 新 DDS 更大时会拒绝修补

## 与 GUI 的关系

扫描与分段逻辑由 `ChunithmAssetsTools.Core` 提供，与 Avalonia GUI 的「修补 DDS」页面完全一致。GUI 额外提供内嵌 DDS 列表、纹理预览、大小对比和一键恢复备份。

> 分发 CLI 时，请把 `ChunithmAssetsTools.Core.dll` 与 `DDSPatcher.exe` 放在同一目录（使用 `dotnet publish` 会自动包含）。
