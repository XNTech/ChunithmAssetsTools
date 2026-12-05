Imports System
Imports ChunithmAssetsTools.Core.Dds
Imports System.IO
Imports System.Text
Imports System.Threading
Imports System.Diagnostics

Module DdsPatcher
    ' DDS 文件头标识
    Private ReadOnly DDS_HEADER As Byte() = {&H44, &H44, &H53, &H20} ' "DDS "
    Private autoPatchMode As Boolean = False
    Private ignoreWarn As Boolean = False
    Public Const Version As String = "v1.3.1"
    Dim currentPath As String = AppDomain.CurrentDomain.BaseDirectory
    Dim targetExePath As String = Path.Combine(currentPath, "DDSExtractor.exe")

    Sub Main()
    ' 检查是否有命令行参数
    Dim commandLineArgs As String() = Environment.GetCommandLineArgs()
    
    ' 如果有参数（第一个参数是程序自身路径）
    If commandLineArgs.Length > 1 Then
        ' 跳过程序自身路径参数
        Dim args As String() = New String(commandLineArgs.Length - 2) {}
        Array.Copy(commandLineArgs, 1, args, 0, args.Length)
        
        ' 处理命令行参数模式
        ProcessCommandLineArgs(args)
        Return
    End If
    
    ' 原有的交互模式代码...
        Console.ForegroundColor = ConsoleColor.DarkCyan
        Console.WriteLine($"DDS 文件修补工具 {Version} by ChilorXN.")
        Console.ForegroundColor = ConsoleColor.DarkYellow
        Console.WriteLine("使用说明: 源文件路径 修改的DDS路径 DDS序号(从1开始)")
        Console.WriteLine("示例: ""C:\files\model.afb"" ""C:\modified\dds_1.dds"" 1")
        Console.ForegroundColor = ConsoleColor.Green
        Console.WriteLine("* 现已支持直接通过命令行调用！")
        Console.WriteLine("* 尝试在bat文件中使用<DDSPatcher.exe路径> <源文件路径> <DDS文件路径> <序号>来批量处理多个afb/svo文件吧")
        Console.ForegroundColor = ConsoleColor.White
        Console.WriteLine("输入 'EnableAutoPatch' 跳过二次确认")
        Console.WriteLine("输入 'DisableAutoPatch' 恢复二次确认")
        Console.WriteLine("输入 'Extractor' 启动同目录下的DDS提取器")
        Console.WriteLine("输入 'exit' 退出程序")

        ' 持续处理循环
        While True
            Console.WriteLine()
            If autoPatchMode Then
                If Not ignoreWarn Then
                    Console.ForegroundColor = ConsoleColor.DarkYellow
                    Console.WriteLine("已启用自动修补模式，将跳过确认直接进行强制修补！")
                    Console.WriteLine("若您没有使用该功能的必要，请使用 'DisableAutoPatch' 命令关闭该功能")
                End If
                Console.ForegroundColor = ConsoleColor.Red
            Else
                Console.ForegroundColor = ConsoleColor.Green
            End If
            Console.Write($"[{(If(autoPatchMode, "自动修补模式", "正常模式"))}]")
            Console.ForegroundColor = ConsoleColor.White
            Console.Write("> ")
            Dim input As String = Console.ReadLine()

            ' 检查特殊命令
            Select Case input.Trim().ToLower()
                Case "exit", "quit"
                    Exit While
                Case "enableautopatch"
                    autoPatchMode = True
                    Console.ForegroundColor = ConsoleColor.Red
                    Console.WriteLine("已启用自动修补模式，将跳过确认直接进行强制修补！")
                    Console.ForegroundColor = ConsoleColor.White
                    Continue While
                Case "disableautopatch"
                    autoPatchMode = False
                    Console.ForegroundColor = ConsoleColor.Green
                    Console.WriteLine("已停用自动修补模式，将恢复二次确认流程")
                    Console.ForegroundColor = ConsoleColor.White
                    Continue While
                Case "extractor"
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
                            Console.WriteLine("已尝试启动DDSExtractor")
                        Catch ex As Exception
                            Console.ForegroundColor = ConsoleColor.Red
                            Console.WriteLine($"启动DDS提取器时出错：{ex.Message}")
                            Console.ForegroundColor = ConsoleColor.White
                        End Try
                    Else
                        Console.ForegroundColor = ConsoleColor.Red
                        Console.WriteLine("错误：在当前目录下未找到DDSExtractor.exe，请确认您是否已经将其放入DDSPatcher所在的文件夹内")
                        Console.ForegroundColor = ConsoleColor.White
                    End If
                    Continue While
                Case "ignorewarn"
                    ignoreWarn = True
                    Console.ForegroundColor = ConsoleColor.Red
                    Console.WriteLine("已启用忽略警告功能，此次使用将不会再次出现自动修补模式的提示！按下Enter前请再三确认！！！")
                    Console.ForegroundColor = ConsoleColor.DarkYellow
                    Console.WriteLine("如需退出，请输入 'Reset' 或重启程序")
                    Console.ForegroundColor = ConsoleColor.White
                    Continue While
                Case "clear"
                    Console.Clear()
                    Continue While
                Case "reset"
                    autoPatchMode = False
                    ignoreWarn = False
                    Console.ForegroundColor = ConsoleColor.DarkCyan
                    Console.WriteLine("设置已重置，将在3秒后清屏...")
                    Console.ForegroundColor = ConsoleColor.White
                    Thread.Sleep(3000)
                    Console.Clear()
                    Continue While
                Case "help", "about", "version"
                    Console.ForegroundColor = ConsoleColor.DarkCyan
                    Console.WriteLine($"DDS 文件修补工具 {Version} by ChilorXN.")
                    Console.ForegroundColor = ConsoleColor.DarkYellow
                    Console.WriteLine("使用说明: 源文件路径 修改的DDS路径 DDS序号(从1开始)")
                    Console.WriteLine("示例: ""C:\files\model.afb"" ""C:\modified\dds_1.dds"" 1")
                    Console.ForegroundColor = ConsoleColor.Green
                    Console.WriteLine("或直接通过命令提示符调用: <DDSPatcher.exe路径> <源文件路径> <DDS文件路径> <序号>")
                    Console.ForegroundColor = ConsoleColor.White
                    Console.WriteLine("输入 'EnableAutoPatch' 跳过二次确认")
                    Console.WriteLine("输入 'DisableAutoPatch' 恢复二次确认")
                    Console.WriteLine("输入 'Extractor' 启动同目录下的DDS提取器(若有)")
                    Console.WriteLine("输入 'clear' 清空屏幕")
                    Console.WriteLine("输入 'reset' 重置设定")
                    Console.WriteLine("输入 'help' 再次查看帮助")
                    Console.WriteLine("输入 'exit' 退出程序")
                    Continue While
            End Select

            ' 处理输入
            ProcessPatchCommand(input)
        End While

        Console.WriteLine("程序已退出")
    End Sub

Private Sub ProcessCommandLineArgs(args As String())
    If args.Length <> 3 Then
        Console.ForegroundColor = ConsoleColor.Red
        Console.WriteLine("错误: 需要3个参数 - 源文件路径 修改的DDS路径 DDS序号")
        Console.WriteLine("用法: DDSPatcher.exe ""源文件路径"" ""修改的DDS路径"" 序号")
        Console.ForegroundColor = ConsoleColor.White
        Return
    End If

    Dim sourceFile As String = args(0)
    Dim modifiedDdsFile As String = args(1)
    Dim ddsIndex As Integer

    ' 验证DDS序号
    If Not Integer.TryParse(args(2), ddsIndex) OrElse ddsIndex < 1 Then
        Console.ForegroundColor = ConsoleColor.Red
        Console.WriteLine("错误: DDS序号必须是大于0的整数")
        Console.ForegroundColor = ConsoleColor.White
        Return
    End If

    ' 验证文件存在
    If Not File.Exists(sourceFile) Then
        Console.ForegroundColor = ConsoleColor.Red
        Console.WriteLine($"错误: 源文件不存在 - {sourceFile}")
        Console.ForegroundColor = ConsoleColor.White
        Return
    End If

    If Not File.Exists(modifiedDdsFile) Then
        Console.ForegroundColor = ConsoleColor.Red
        Console.WriteLine($"错误: 修改的DDS文件不存在 - {modifiedDdsFile}")
        Console.ForegroundColor = ConsoleColor.White
        Return
    End If

    ' 获取文件扩展名
    Dim extension As String = Path.GetExtension(sourceFile).ToLower()
    If extension <> ".afb" AndAlso extension <> ".svo" Then
        Console.ForegroundColor = ConsoleColor.Red
        Console.WriteLine($"错误: 不支持的文件类型 - {extension} (仅支持 .afb 和 .svo)")
        Console.ForegroundColor = ConsoleColor.White
        Return
    End If

    Try
        ' 在命令行模式下自动启用自动修补模式
        autoPatchMode = True
        PatchDdsFile(sourceFile, modifiedDdsFile, ddsIndex, extension = ".afb")
    Catch ex As Exception
        Console.ForegroundColor = ConsoleColor.Red
        Console.WriteLine($"修补过程中出错: {ex.Message}")
        Console.ForegroundColor = ConsoleColor.White
    End Try
End Sub

    Private Sub ProcessPatchCommand(input As String)
        Dim args As String() = ParseCommandLine(input)

        If args.Length <> 3 Then
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine("错误: 需要3个参数 - 源文件路径 修改的DDS路径 DDS序号")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        Dim sourceFile As String = args(0)
        Dim modifiedDdsFile As String = args(1)
        Dim ddsIndex As Integer

        ' 验证DDS序号
        If Not Integer.TryParse(args(2), ddsIndex) OrElse ddsIndex < 1 Then
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine("错误: DDS序号必须是大于0的整数")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        ' 验证文件存在
        If Not File.Exists(sourceFile) Then
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine($"错误: 源文件不存在 - {sourceFile}")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        If Not File.Exists(modifiedDdsFile) Then
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine($"错误: 修改的DDS文件不存在 - {modifiedDdsFile}")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        ' 获取文件扩展名
        Dim extension As String = Path.GetExtension(sourceFile).ToLower()
        If extension <> ".afb" AndAlso extension <> ".svo" Then
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine($"错误: 不支持的文件类型 - {extension} (仅支持 .afb 和 .svo)")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        Try
            PatchDdsFile(sourceFile, modifiedDdsFile, ddsIndex, extension = ".afb")
        Catch ex As Exception
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine($"修补过程中出错: {ex.Message}")
            Console.ForegroundColor = ConsoleColor.White
        End Try
    End Sub

    Private Sub PatchDdsFile(sourceFile As String, modifiedDdsFile As String, ddsIndex As Integer, isAfbFile As Boolean)
        ' 读取源文件
        Dim sourceData As Byte() = File.ReadAllBytes(sourceFile)

        ' 查找所有DDS位置
        Dim ddsPositions As List(Of DdsInfo) = LocateAllDdsFiles(sourceData, isAfbFile)

        ' 检查请求的DDS索引是否有效
        If ddsIndex > ddsPositions.Count Then
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine($"错误: 文件中只包含 {ddsPositions.Count} 个DDS文件，无法访问第 {ddsIndex} 个")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        Dim targetDds As DdsInfo = ddsPositions(ddsIndex - 1)

        ' 读取修改后的DDS文件
        Dim modifiedDdsData As Byte() = File.ReadAllBytes(modifiedDdsFile)

        ' 验证DDS头
        If modifiedDdsData.Length < 4 OrElse
           Not (modifiedDdsData(0) = DDS_HEADER(0) AndAlso
           modifiedDdsData(1) = DDS_HEADER(1) AndAlso
           modifiedDdsData(2) = DDS_HEADER(2) AndAlso
           modifiedDdsData(3) = DDS_HEADER(3)) Then
            Console.ForegroundColor = ConsoleColor.Red
            Console.WriteLine("错误: 修改的DDS文件没有有效的DDS头")
            Console.ForegroundColor = ConsoleColor.White
            Return
        End If

        ' 验证大小
        If modifiedDdsData.Length <> targetDds.Length Then
            Console.ForegroundColor = ConsoleColor.DarkYellow
            Console.WriteLine($"警告: DDS大小不匹配 (原: {targetDds.Length} 字节, 新: {modifiedDdsData.Length} 字节, 相差 {modifiedDdsData.Length - targetDds.Length} 字节)")
            Console.WriteLine($"原DDS位置: 文件偏移 0x{targetDds.StartOffset:X8}")
            Console.ForegroundColor = ConsoleColor.White

            ' 如果新DDS比原DDS大，直接拒绝
            If modifiedDdsData.Length > targetDds.Length Then
                Console.ForegroundColor = ConsoleColor.Red
                Console.WriteLine("错误: 新DDS比原DDS大，无法修补")
                Console.ForegroundColor = ConsoleColor.White
                Return
            End If

            ' 如果新DDS比原DDS小，根据模式处理
            If Not autoPatchMode Then
                Console.WriteLine("信息: 检测到新DDS比原DDS小，可尝试使用强制修补")
                Console.ForegroundColor = ConsoleColor.DarkYellow
                Console.WriteLine("警告: 强制修补可能会导致问题!")
                Console.ForegroundColor = ConsoleColor.White
                Console.WriteLine("是否要使用强制修补? (y/n)")
                Dim response As String = Console.ReadLine().Trim().ToLower()

                If response <> "y" AndAlso response <> "yes" Then
                    Console.WriteLine("修补已取消")
                    Return
                End If

                ' 二次确认
                Console.ForegroundColor = ConsoleColor.Red
                Console.WriteLine("确定要使用强制修补吗? 这可能会破坏文件结构! (yes/no)")
                Console.ForegroundColor = ConsoleColor.White
                Dim confirm As String = Console.ReadLine().Trim().ToLower()

                If confirm <> "yes" Then
                    Console.WriteLine("修补已取消")
                    Return
                End If
            Else
                Console.ForegroundColor = ConsoleColor.DarkYellow
                Console.WriteLine("警告：检测到已启用自动修补模式，将跳过二次确认直接进行强制修补！")
                Console.ForegroundColor = ConsoleColor.White
            End If
        End If

        ' 创建备份
        Dim backupFile As String = sourceFile & ".bak"
        If Not File.Exists(backupFile) Then
            File.Copy(sourceFile, backupFile)
            Console.ForegroundColor = ConsoleColor.Green
            Console.WriteLine($"已创建备份文件: {backupFile}")
            Console.ForegroundColor = ConsoleColor.White
        End If

        ' 执行修补
        If modifiedDdsData.Length < targetDds.Length Then
            ' 仅覆盖修改后的DDS部分，保留剩余部分不变
            Array.Copy(modifiedDdsData, 0, sourceData, targetDds.StartOffset, modifiedDdsData.Length)
            Console.ForegroundColor = ConsoleColor.DarkYellow
            Console.WriteLine($"警告: 仅修补了前 {modifiedDdsData.Length} 字节，保留了原DDS的 {targetDds.Length - modifiedDdsData.Length} 字节未修改")
            Console.ForegroundColor = ConsoleColor.White
        Else
            ' 完全替换
            Array.Copy(modifiedDdsData, 0, sourceData, targetDds.StartOffset, targetDds.Length)
        End If

        ' 保存修改后的文件
        File.WriteAllBytes(sourceFile, sourceData)
        Console.ForegroundColor = ConsoleColor.Green
        Console.WriteLine($"成功将第 {ddsIndex} 个DDS修补到 {sourceFile}")
        Console.ForegroundColor = ConsoleColor.White
    End Sub

    Private Function LocateAllDdsFiles(fileData As Byte(), isAfbFile As Boolean) As List(Of DdsInfo)
        ' 扫描与分段逻辑由共享的 ChunithmAssetsTools.Core 提供，
        ' 与 GUI 和 DDSExtractor 保持完全一致。
        Dim entries = EmbeddedDdsScanner.Scan(fileData, isAfbFile)
        Dim ddsList As New List(Of DdsInfo)()
        For Each entry In entries
            ddsList.Add(New DdsInfo With {
                .StartOffset = entry.Offset,
                .Length = entry.Length
            })
        Next
        Return ddsList
    End Function
    Private Function ParseCommandLine(input As String) As String()
        Dim args As New List(Of String)()
        Dim currentArg As New StringBuilder()
        Dim inQuotes As Boolean = False

        For Each c As Char In input
            If c = """"c Then
                inQuotes = Not inQuotes
            ElseIf Not inQuotes AndAlso Char.IsWhiteSpace(c) Then
                If currentArg.Length > 0 Then
                    args.Add(currentArg.ToString())
                    currentArg.Clear()
                End If
            Else
                currentArg.Append(c)
            End If
        Next

        If currentArg.Length > 0 Then
            args.Add(currentArg.ToString())
        End If

        Return args.ToArray()
    End Function

    Private Structure DdsInfo
        Public StartOffset As Integer
        Public Length As Integer
    End Structure
End Module