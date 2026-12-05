using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Threading;
using ChunithmAssetsTools.Gui.Models;
using ChunithmAssetsTools.Gui.ViewModels;

namespace ChunithmAssetsTools.Gui.Views.Controls;

public partial class LogPanel : UserControl
{
    private ObservableCollection<LogEntry>? _logs;

    public LogPanel()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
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
            ScrollToEnd();
        }
    }

    private void OnLogsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Dispatcher.UIThread.Post(ScrollToEnd, DispatcherPriority.Background);
    }

    private void ScrollToEnd()
    {
        if (_logs is { Count: > 0 })
        {
            LogList.ScrollIntoView(_logs[^1]);
        }
    }
}
