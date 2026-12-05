using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using ChunithmAssetsTools.Core.Analysis;
using ChunithmAssetsTools.Core.Dds;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ChunithmAssetsTools.Gui.ViewModels;

/// <summary>Decodes a DDS file into a bitmap for the preview panel.</summary>
public partial class DdsPreviewViewModel : ViewModelBase
{
    private int _loadVersion;

    [ObservableProperty]
    private Bitmap? _image;

    [ObservableProperty]
    private bool _hasImage;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _message = "选择左侧的文件以预览纹理";

    [ObservableProperty]
    private string _sourceName = "未选择";

    [ObservableProperty]
    private string _format = "-";

    [ObservableProperty]
    private string _resolution = "-";

    [ObservableProperty]
    private string _mipmaps = "-";

    [ObservableProperty]
    private string _fileSize = "-";

    [ObservableProperty]
    private string _fullPath = "";

    public async Task LoadFileAsync(string filePath)
    {
        if (!File.Exists(filePath))
        {
            SetError("文件不存在，无法预览");
            return;
        }

        var version = ++_loadVersion;
        IsLoading = true;
        Message = "正在读取文件...";

        try
        {
            var data = await Task.Run(() => File.ReadAllBytes(filePath));
            await LoadBytesCoreAsync(data, Path.GetFileName(filePath), filePath, version);
        }
        catch (Exception ex)
        {
            if (version == _loadVersion)
            {
                SetError($"预览失败: {ex.Message}");
            }
        }
        finally
        {
            if (version == _loadVersion)
            {
                IsLoading = false;
            }
        }
    }

    public async Task LoadBytesAsync(byte[] data, string label, string? filePath = null)
    {
        var version = ++_loadVersion;
        IsLoading = true;
        Message = "正在解码纹理...";

        try
        {
            await LoadBytesCoreAsync(data, label, filePath, version);
        }
        catch (Exception ex)
        {
            if (version == _loadVersion)
            {
                SetError($"预览失败: {ex.Message}");
            }
        }
        finally
        {
            if (version == _loadVersion)
            {
                IsLoading = false;
            }
        }
    }

    public void Reset(string message = "选择左侧的文件以预览纹理")
    {
        _loadVersion++;
        DisposeImage();
        HasImage = false;
        IsLoading = false;
        Message = message;
        SourceName = "未选择";
        Format = "-";
        Resolution = "-";
        Mipmaps = "-";
        FileSize = "-";
        FullPath = "";
    }

    private async Task LoadBytesCoreAsync(byte[] data, string label, string? filePath, int version)
    {
        var metadataParsed = DdsFileMetadata.TryParse(data, out var metadata, out _);
        if (version != _loadVersion)
        {
            return;
        }

        SourceName = label;
        FullPath = filePath ?? "";
        FileSize = DdsByteSize.Format(data.Length);
        if (metadataParsed && metadata is not null)
        {
            Format = metadata.Encoding;
            Resolution = metadata.Resolution;
            Mipmaps = metadata.MipLevels.ToString();
        }
        else
        {
            Format = "无效的 DDS";
            Resolution = "-";
            Mipmaps = "-";
        }

        var decodeResult = await Task.Run(() => DdsImageDecoder.Decode(data));
        if (version != _loadVersion)
        {
            return;
        }

        if (!decodeResult.Success || decodeResult.Image is null)
        {
            SetError(decodeResult.Error ?? "此格式暂不支持预览");
            return;
        }

        var bitmap = CreateBitmap(decodeResult.Image);
        if (version != _loadVersion)
        {
            bitmap.Dispose();
            return;
        }

        var oldImage = Image;
        Image = bitmap;
        HasImage = true;
        Message = "";
        if (oldImage is not null)
        {
            Dispatcher.UIThread.Post(() => oldImage.Dispose(), DispatcherPriority.Background);
        }
    }

    private void SetError(string message)
    {
        DisposeImage();
        HasImage = false;
        Message = message;
    }

    private void DisposeImage()
    {
        var old = Image;
        Image = null;
        old?.Dispose();
    }

    private static WriteableBitmap CreateBitmap(DdsImage image)
    {
        var bitmap = new WriteableBitmap(
            new PixelSize(image.Width, image.Height),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Premul);

        using var framebuffer = bitmap.Lock();
        var rowBytes = image.Width * 4;
        var row = new byte[rowBytes];
        var source = image.Bgra32;

        for (var y = 0; y < image.Height; y++)
        {
            var sourceRow = y * rowBytes;
            for (var x = 0; x < rowBytes; x += 4)
            {
                var sourceIndex = sourceRow + x;
                var alpha = source[sourceIndex + 3];
                row[x] = (byte)(source[sourceIndex] * alpha / 255);
                row[x + 1] = (byte)(source[sourceIndex + 1] * alpha / 255);
                row[x + 2] = (byte)(source[sourceIndex + 2] * alpha / 255);
                row[x + 3] = alpha;
            }

            Marshal.Copy(row, 0, IntPtr.Add(framebuffer.Address, y * framebuffer.RowBytes), rowBytes);
        }

        return bitmap;
    }
}
