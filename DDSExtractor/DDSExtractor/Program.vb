Imports System
Imports ChunithmAssetsTools.Core.Dds
Imports System.IO
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Threading

Module DdsExtractor
    Public Const Version As String = "v1.2.6"
    Dim currentPath As String = AppDomain.CurrentDomain.BaseDirectory
    Dim targetExePath As String = Path.Combine(currentPath, "DDSPatcher.exe")
    Dim FolderMode As Boolean = False
    Dim NoFolder As Boolean = False
    Dim Recursion As Boolean = False
    Dim OutputPathSetting As String = ""

    Sub Main()
        Console.ForegroundColor = ConsoleColor.DarkCyan
        Console.WriteLine($"DDS 文件提取工具 {Version} by ChilorXN.")
        Console.ForegroundColor = ConsoleColor.DarkYellow
        Console.WriteLine("请拖放要处理的 .afb 或 .svo 文件到窗口，或输入文件路径(支持多个文件)")
        Console.WriteLine("或使用SwitchMode命令切换至文件夹模式后拖放/输入文件夹路径")
        Console.ForegroundColor = ConsoleColor.White
        Console.WriteLine("输入 'Patcher' 启动同目录下的DDS修补工具")
        Console.WriteLine("输入 'help' 查看更多帮助")
        Console.WriteLine("输入 'exit' 退出程序")

        ' 持续处理循环
        While True
            Console.WriteLine()
            Console.ForegroundColor = ConsoleColor.Blue
            Console.Write("[Extractor]")
            Console.ForegroundColor = ConsoleColor.White
            If FolderMode = True Then
                Console.Write("(FolderMode)")
                If Recursion = True Then
                    Console.ForegroundColor = ConsoleColor.Green
                    Console.Write("(R)")
                    Console.ForegroundColor = ConsoleColor.White
                    Console.Write("> ")
                Else
                    Console.Write("> ")
                End If
            Else
                Console.Write("> ")
            End If
            Dim input As String = Console.ReadLine()

            ' 检查特殊命令
            Select Case input.Trim().ToLower()
                Case "patcher"
                    Console.WriteLine($"当前路径：{currentPath}")
                    If File.Exists(targetExePath) Then
                        Console.ForegroundColor = ConsoleColor.Green
                        Console.WriteLine("正在启动...")
                        Console.ForegroundColor = ConsoleColor.White
                        Try
                            ' 使用Process启动程序（不等待退出）
                            Dim processInfo As New ProcessStartInfo() With {
                                .FileName = targetExePath,
                                .UseShellExecute = True  ' 使用Shell执行可以避免阻塞
                            }

                            Process.Start(processInfo)
                            Console.WriteLine("已尝试启动DDSPatcher")
                        Catch ex As Exception
                            Console.ForegroundColor = ConsoleColor.Red
                            Console.WriteLine($"启动DDS修补工具时出错：{ex.Message}")
                            Console.ForegroundColor = ConsoleColor.White
                        End Try
                    Else
                        Console.ForegroundColor = ConsoleColor.Red
                        Console.WriteLine("错误：在当前目录下未找到DDSPatcher.exe，请确认您是否已经将其放入DDSExtractor所在的文件夹内")
                        Console.ForegroundColor = ConsoleColor.White
                    End If
                    Continue While
                Case "switchmode", "switch"
                    If FolderMode = False Then
                        FolderMode = True
                        Console.ForegroundColor = ConsoleColor.Green
                        Console.WriteLine("已切换至文件夹模式，将自动处理文件夹内的所有afb/svo文件")
                        Console.ForegroundColor = ConsoleColor.White
                    Else
                        FolderMode = False
                        Console.ForegroundColor = ConsoleColor.Green
                        Console.WriteLine("已切换至正常模式")
                        Console.ForegroundColor = ConsoleColor.White
                    End If
                    Continue While
                Case "scanmode"
                    If FolderMode = True Then
                        If Recursion = False Then
                            If String.IsNullOrWhiteSpace(OutputPathSetting) Or Not Directory.Exists(OutputPathSetting) Then
                                Console.ForegroundColor = ConsoleColor.DarkYellow
                                Console.WriteLine("警告：该功能尚未经过充分测试，为避免破坏原有的目录结构，建议先使用 'SetPath' 命令设置有效的输出路径")
                            End If
                            Recursion = True
                            Console.ForegroundColor = ConsoleColor.Green
                            Console.WriteLine("已启用递归扫描，将自动处理子目录内的文件")
                            Console.ForegroundColor = ConsoleColor.White
                        Else
                            Recursion = False
                            Console.ForegroundColor = ConsoleColor.Green
                            Console.WriteLine("已停用递归扫描，将仅处理当前目录内的文件")
                            Console.ForegroundColor = ConsoleColor.White
                        End If
                    Else
                        Console.ForegroundColor = ConsoleColor.Red
                        Console.WriteLine("请在文件夹模式下设置！")
                        Console.ForegroundColor = ConsoleColor.White
                    End If
                    Continue While
                Case "setpath"
                    Console.ForegroundColor = ConsoleColor.DarkCyan
                    Console.WriteLine("请设置输出路径")
                    Console.ForegroundColor = ConsoleColor.Blue
                    Console.Write("[Extractor]")
                    Console.ForegroundColor = ConsoleColor.White
                    Console.Write("(SetPath)> ")
                    Dim PathSetting As String = Console.ReadLine
                    If String.IsNullOrWhiteSpace(PathSetting) Then
                        Console.ForegroundColor = ConsoleColor.Red
                        Console.WriteLine("请输入路径！")
                        Console.ForegroundColor = ConsoleColor.White
                    Else
                        If Not Directory.Exists(PathSetting) Then
                            Console.ForegroundColor = ConsoleColor.Red
                            Console.WriteLine("路径不存在！")
                            Console.ForegroundColor = ConsoleColor.White
                        Else
                            OutputPathSetting = PathSetting
                            PathSetting = ""
                            Console.ForegroundColor = ConsoleColor.Green
                            Console.WriteLine("设置成功！")
                            Console.ForegroundColor = ConsoleColor.White
                        End If
                    End If
                    Continue While
                Case "outputmode"
                    If NoFolder = False Then
                        If Not String.IsNullOrWhiteSpace(OutputPathSetting) And Directory.Exists(OutputPathSetting) Then
                            NoFolder = True
                            Console.ForegroundColor = ConsoleColor.Green
                            Console.WriteLine("输出模式设置成功，将直接输出文件，不再为每个文件创建独立的文件夹")
                            Console.ForegroundColor = ConsoleColor.White
                        Else
                            Console.ForegroundColor = ConsoleColor.Red
                            Console.WriteLine("请先设置有效的输出目录！")
                            Console.ForegroundColor = ConsoleColor.White
                        End If
                    Else
                        NoFolder = False
                        Console.ForegroundColor = ConsoleColor.Green
                        Console.WriteLine("输出模式设置成功，将会为每个afb/svo文件创建独立的文件夹")
                        Console.ForegroundColor = ConsoleColor.White
                    End If
                    Continue While
                Case "clear"
                    Console.Clear()
                    Continue While
                Case "reset"
                    FolderMode = False
                    Recursion = False
                    NoFolder = False
                    OutputPathSetting = ""
                    Console.ForegroundColor = ConsoleColor.DarkCyan
                    Console.WriteLine("设置已重置！")
                    Console.ForegroundColor = ConsoleColor.White
                    Thread.Sleep(3000)
                    Console.Clear()
                    Continue While
                Case "help", "about", "version"
                    Console.ForegroundColor = ConsoleColor.DarkCyan
                    Console.WriteLine($"DDS 文件提取工具 {Version} by ChilorXN.")
                    Console.ForegroundColor = ConsoleColor.DarkYellow
                    Console.WriteLine("请拖放要处理的 .afb 或 .svo 文件到窗口，或输入文件路径(支持多个文件)")
                    Console.ForegroundColor = ConsoleColor.White
                    Console.WriteLine("输入 'SwitchMode' 切换工作模式")
                    Console.WriteLine("输入 'OutputMode' 切换输出模式")
                    Console.WriteLine("输入 'SetPath' 设置输出路径")
                    Console.WriteLine("输入 'ScanMode' 设置文件夹模式下是否递归扫描")
                    Console.WriteLine("输入 'Patcher' 启动同目录下的DDS修补工具")
                    Console.WriteLine("输入 'clear' 清空屏幕")
                    Console.WriteLine("输入 'reset' 重置所有设置并清空屏幕")
                    Console.WriteLine("输入 'help' 再次查看帮助")
                    Console.WriteLine("输入 'exit' 退出程序")
                    Continue While
                Case "exit", "quit"
                    Exit While
            End Select

            ' 处理输入的文件
            ProcessInputFiles(input)
        End While

        Console.WriteLine("程序已退出")
    End Sub

    Private Sub ProcessInputFiles(input As String)
        ' 处理拖放的文件路径(Windows终端会用引号包裹带空格的文件路径)
        Dim filePaths As New List(Of String)()
        Dim inQuotes As Boolean = False
        Dim currentPath As New System.Text.StringBuilder()

        For Each c As Char In input
            If c = """"c Then
                If inQuotes Then
                    ' 结束引号包裹的路径
                    filePaths.Add(currentPath.ToString())
                    currentPath.Clear()
                    inQuotes = False
                Else
                    ' 开始引号包裹的路径
                    inQuotes = True
                End If
            ElseIf Not inQuotes AndAlso Char.IsWhiteSpace(c) Then
                ' 非引号包裹的空格分隔符
                If currentPath.Length > 0 Then
                    filePaths.Add(currentPath.ToString())
                    currentPath.Clear()
                End If
            Else
                ' 添加到当前路径
                currentPath.Append(c)
            End If
        Next

        ' 添加最后一个路径
        If currentPath.Length > 0 Then
            filePaths.Add(currentPath.ToString())
        End If

        ' 处理每个文件或文件夹
        For Each filePath In filePaths
            If Not String.IsNullOrWhiteSpace(filePath) Then
                Try
                    If FolderMode Then
                        ' 文件夹模式：处理文件夹内的所有afb/svo文件
                        ProcessFolder(filePath)
                    Else
                        ' 正常模式：处理单个文件
                        ProcessFile(filePath)
                    End If
                Catch ex As Exception
                    Console.ForegroundColor = ConsoleColor.Red
                    Console.WriteLine($"处理文件 {filePath} 时出错: {ex.Message}")
                    Console.ForegroundColor = ConsoleColor.White
                End Try
            End If
        Next
    End Sub

    Private Sub ProcessFolder(folderPath As String)
        If Not Directory.Exists(folderPath) Then
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine($"文件夹或命令不存在: {folderPath}")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        Console.ForegroundColor = ConsoleColor.DarkCyan
        Console.WriteLine($"正在扫描文件夹: {folderPath}")
        Console.ForegroundColor = ConsoleColor.White

        ' 获取所有afb和svo文件
        ' 如果你需要同时获取子目录中的文件，请将'SearchOption.TopDirectoryOnly'改为'SearchOption.AllDirectories'
        Dim files As String()
        If Recursion = True Then
            files = Directory.GetFiles(folderPath, "*.afb", SearchOption.AllDirectories)
            files = files.Concat(Directory.GetFiles(folderPath, "*.svo", SearchOption.AllDirectories)).ToArray()
        Else
            files = Directory.GetFiles(folderPath, "*.afb", SearchOption.TopDirectoryOnly)
            files = files.Concat(Directory.GetFiles(folderPath, "*.svo", SearchOption.TopDirectoryOnly)).ToArray()
        End If

        If files.Length = 0 Then
            Console.ForegroundColor = ConsoleColor.DarkYellow
            Console.WriteLine($"文件夹中没有找到afb或svo文件")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        Console.WriteLine($"找到 {files.Length} 个文件需要处理")

        Dim successCount As Integer = 0
        Dim failCount As Integer = 0

        For Each filePath In files
            Try
                ProcessFile(filePath)
                successCount += 1
            Catch ex As Exception
                Console.ForegroundColor = ConsoleColor.Red
                Console.WriteLine($"处理文件 {Path.GetFileName(filePath)} 时出错: {ex.Message}")
                Console.ForegroundColor = ConsoleColor.White
                failCount += 1
            End Try
        Next

        Console.ForegroundColor = ConsoleColor.Green
        Console.WriteLine($"文件夹处理完成: {successCount} 个成功, {failCount} 个失败")
        Console.ForegroundColor = ConsoleColor.White
    End Sub


    Private Sub ProcessFile(filePath As String)
        If Not File.Exists(filePath) Then
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine($"文件或命令不存在: {filePath}")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        Dim extension As String = Path.GetExtension(filePath).ToLower()
        If extension <> ".afb" AndAlso extension <> ".svo" Then
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine($"不支持的文件类型: {filePath} (仅支持 .afb 和 .svo)")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        Console.WriteLine($"正在处理文件: {filePath}")

        Dim fileData As Byte() = File.ReadAllBytes(filePath)
        Dim ddsList As List(Of Byte()) = ExtractDdsFiles(fileData, extension = ".afb")

        Console.WriteLine($"找到 {ddsList.Count} 个 DDS 文件")

        ' 保存提取的 DDS 文件
        Dim baseName As String = Path.GetFileNameWithoutExtension(filePath)
        Dim outputDir As String = ""

        '检查输出路径覆写设置
        If String.IsNullOrWhiteSpace(OutputPathSetting) Then
            outputDir = Path.Combine(Path.GetDirectoryName(filePath), $"{baseName}_extracted")
        Else
            If Not Directory.Exists(OutputPathSetting) Then '防止用户点炒饭
                Console.ForegroundColor = ConsoleColor.Red
                Console.WriteLine("输出路径无效！将使用默认路径保存")
                Console.ForegroundColor = ConsoleColor.White
                outputDir = Path.Combine(Path.GetDirectoryName(filePath), $"{baseName}_extracted")
            Else
                If NoFolder = True Then
                    outputDir = OutputPathSetting
                Else
                    outputDir = Path.Combine(OutputPathSetting, $"{baseName}_extracted")
                End If
            End If
        End If

        If NoFolder = False Then
            Directory.CreateDirectory(outputDir)
        End If

        For i As Integer = 0 To ddsList.Count - 1
            Dim outputPath As String = Path.Combine(outputDir, $"{baseName}_{i + 1}.dds")
            File.WriteAllBytes(outputPath, ddsList(i))
            Console.ForegroundColor = ConsoleColor.Green
            Console.WriteLine($"已保存: {outputPath}")
            Console.ForegroundColor = ConsoleColor.White
        Next
    End Sub

    Private Function ExtractDdsFiles(fileData As Byte(), isAfbFile As Boolean) As List(Of Byte())
        ' 扫描与分段逻辑由共享的 ChunithmAssetsTools.Core 提供，
        ' 与 GUI 和 DDSPatcher 保持完全一致。
        Dim entries = EmbeddedDdsScanner.Scan(fileData, isAfbFile)
        Dim ddsFiles As New List(Of Byte())()
        For Each entry In entries
            ddsFiles.Add(entry.CopyFrom(fileData))
        Next
        Return ddsFiles
    End Function
End Module
