using System;
using System.Diagnostics;
using System.IO;
using ChunithmAssetsTools.Core.Analysis;

namespace DdsBatchAnalyzer
{
    internal class Program
    {
        private static void Main()
        {
            Console.WriteLine("=== DDS 批量分析工具 ===\n");
            Console.WriteLine("Version: 1.02");
            Console.WriteLine("Author: ChilorXN.\n");

            // 获取目标文件夹路径
            var targetPath = GetTargetFolder();
            if (string.IsNullOrEmpty(targetPath))
            {
                Console.WriteLine("未选择有效文件夹，程序退出。");
                Pause();
                return;
            }

            Console.WriteLine($"\n目标文件夹: {targetPath}");
            Console.WriteLine("正在扫描 DDS 文件...");

            try
            {
                var service = new DdsAnalysisService();
                var result = service.Analyze(targetPath, recursive: true, new ConsoleProgress());

                Console.WriteLine("\n");

                if (result.TotalCount == 0)
                {
                    Console.WriteLine("未找到任何 DDS 文件。");
                    Pause();
                    return;
                }

                // 生成 CSV 文件（与 GUI 共用同一写入实现）
                var csvPath = Path.Combine(targetPath, "manifest.csv");
                DdsCsvWriter.Write(csvPath, result.Records);

                Console.WriteLine("=== 分析完成 ===");
                Console.WriteLine($"成功: {result.SuccessCount} 个文件");
                Console.WriteLine($"失败: {result.ErrorCount} 个文件");
                Console.WriteLine($"总计: {result.TotalCount} 个文件");
                Console.WriteLine($"\nCSV 文件已保存至: {csvPath}");

                // 可选：打开 CSV 文件所在文件夹
                Console.Write("\n是否打开 CSV 所在文件夹？(Y/N): ");
                if (Console.ReadLine()?.Trim().ToUpperInvariant() == "Y")
                {
                    OpenContainingFolder(csvPath);
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"分析失败: {ex.Message}");
                Console.ResetColor();
            }

            Pause();
        }

        private static string? GetTargetFolder()
        {
            Console.WriteLine("请输入要分析的文件夹路径（或拖拽文件夹至此）:");
            var input = Console.ReadLine()?.Trim().Trim('"');

            if (!string.IsNullOrEmpty(input) && Directory.Exists(input))
            {
                return input;
            }

            Console.WriteLine("路径无效，请重试。");
            return null;
        }

        private static void OpenContainingFolder(string path)
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"/select,\"{path}\"",
                        UseShellExecute = true,
                    });
                }
                else
                {
                    var directory = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(directory))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = OperatingSystem.IsMacOS() ? "open" : "xdg-open",
                            Arguments = $"\"{directory}\"",
                            UseShellExecute = false,
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"打开文件夹失败: {ex.Message}");
            }
        }

        private static void Pause()
        {
            Console.WriteLine("\n按任意键退出...");
            try
            {
                Console.ReadKey();
            }
            catch (InvalidOperationException)
            {
                // 输入被重定向时没有可读取的按键。
            }
        }

        private sealed class ConsoleProgress : IProgress<DdsAnalysisProgress>
        {
            public void Report(DdsAnalysisProgress value)
            {
                if (value.Total > 0 && value.Current > 0 && !string.IsNullOrEmpty(value.CurrentFile))
                {
                    Console.Write($"\r处理进度: {value.Current}/{value.Total} - {Path.GetFileName(value.CurrentFile)}");
                }
            }
        }
    }
}
