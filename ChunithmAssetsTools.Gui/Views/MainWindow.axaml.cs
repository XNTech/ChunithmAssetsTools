using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using ChunithmAssetsTools.Gui.Services;
using ChunithmAssetsTools.Gui.ViewModels;

namespace ChunithmAssetsTools.Gui.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragEnterEvent, OnDragEnter);
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
        AddHandler(DragDrop.DropEvent, OnDrop);

        Opened += (_, _) =>
        {
            WindowTheme.Apply(this);
            if (Application.Current is { } app)
            {
                app.ActualThemeVariantChanged += (_, _) => WindowTheme.Apply(this);
            }
        };
    }

    private void OnDragEnter(object? sender, DragEventArgs e)
    {
        UpdateDragEffects(e);
        DropOverlay.IsVisible = e.DragEffects != DragDropEffects.None;
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        UpdateDragEffects(e);
    }

    private void OnDragLeave(object? sender, DragEventArgs e)
    {
        DropOverlay.IsVisible = false;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        DropOverlay.IsVisible = false;
        var files = e.DataTransfer.TryGetFiles();
        if (files is null || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        var paths = files.Select(item => item.TryGetLocalPath())
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Cast<string>()
            .ToList();

        if (paths.Count > 0)
        {
            await viewModel.HandleDropAsync(paths);
        }
    }

    private static void UpdateDragEffects(DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }
}
