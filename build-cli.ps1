# 发布 3 个 CLI 工具（DDSAnalyzer / DDSExtractor / DDSPatcher）到 artifacts\publish\win-x64\CLI（框架依赖 win-x64）
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

$projects = @(
    'DDSAnalyzer\DDSAnalyzer\DDSAnalyzer\DDSAnalyzer.csproj',
    'DDSExtractor\DDSExtractor\DDSExtractor.vbproj',
    'DDSPatcher\DDSPatcher\DDSPatcher.vbproj'
)

foreach ($p in $projects) {
    $project = Join-Path $root $p
    $output  = Join-Path $root 'artifacts\publish\win-x64\CLI'

    dotnet publish $project -c Release -r win-x64 --self-contained false -o $output
    if ($LASTEXITCODE -ne 0) {
        Write-Error "CLI 发布失败：$p（exit code: $LASTEXITCODE）"
        exit $LASTEXITCODE
    }
}

Write-Host "`nCLI 已发布到 $(Join-Path $root 'artifacts\publish\win-x64\CLI')" -ForegroundColor Green
exit 0
