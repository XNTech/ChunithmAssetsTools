using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.VisualTree;
using ChunithmAssetsTools.Gui.Models;
using ChunithmAssetsTools.Gui.ViewModels;

namespace ChunithmAssetsTools.Gui.Views.Controls;

public partial class LogPanel : UserControl
{
    private ObservableCollection<LogEntry>? _logs;
    private bool _scrollToEndPending;

    public LogPanel()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        LogList.LayoutUpdated += OnLogListLayoutUpdated;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_logs is not null)
        {
            _logs.CollectionChanged -= OnLogsChanged;
            _logs = null;
        }

        if (DataContext is PageViewModelBase viewModel)
        {
            _logs = viewModel.Logs;
            _logs.CollectionChanged += OnLogsChanged;

            // The list still has no containers at this point, so scrolling to the
            // newest entry has to wait for the first layout pass.
            _scrollToEndPending = true;
        }
    }

    private void OnLogsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Follow new entries only while the user is already reading the bottom of the log.
        if (IsScrolledToEnd())
        {
            _scrollToEndPending = true;
        }
    }

    private void OnLogListLayoutUpdated(object? sender, EventArgs e)
    {
        if (!_scrollToEndPending || _logs is not { Count: > 0 })
        {
            return;
        }

        _scrollToEndPending = false;
        LogList.ScrollIntoView(_logs[^1]);
    }

    private bool IsScrolledToEnd()
    {
        var scrollViewer = LogList.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        if (scrollViewer is null)
        {
            return true;
        }

        return scrollViewer.Offset.Y + scrollViewer.Viewport.Height >= scrollViewer.Extent.Height - 1;
    }
}
