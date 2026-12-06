# 发布 GUI 到 artifacts\publish\win-x64\GUI（框架依赖 win-x64）
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

$project = Join-Path $root 'ChunithmAssetsTools.Gui\ChunithmAssetsTools.Gui.csproj'
$output  = Join-Path $root 'artifacts\publish\win-x64\GUI'

dotnet publish $project -c Release -r win-x64 --self-contained false -o $output
if ($LASTEXITCODE -ne 0) {
    Write-Error "GUI 发布失败（exit code: $LASTEXITCODE）"
    exit $LASTEXITCODE
}

Write-Host "`nGUI 已发布到 $output" -ForegroundColor Green
exit 0
