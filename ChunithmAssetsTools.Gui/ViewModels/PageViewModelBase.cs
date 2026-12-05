using System.Collections.ObjectModel;
using System.Collections.Specialized;
using ChunithmAssetsTools.Gui.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChunithmAssetsTools.Gui.ViewModels;

/// <summary>Shared state and helpers for one GUI page.</summary>
public abstract partial class PageViewModelBase : ViewModelBase
{
    protected PageViewModelBase()
    {
        Logs.CollectionChanged += OnLogsChanged;
    }

    public abstract string Title { get; }

    public abstract string Subtitle { get; }

    public ObservableCollection<LogEntry> Logs { get; } = [];

    public DdsPreviewViewModel Preview { get; } = new();

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private double _progress;

    [ObservableProperty]
    private string _statusText = "就绪";

    public string ProgressText => $"{Progress:0}%";

    public bool HasLogs => Logs.Count > 0;

    public virtual Task HandleDropAsync(IReadOnlyList<string> paths) => Task.CompletedTask;

    public virtual void OnNavigatedTo()
    {
    }

    protected void Log(LogLevel level, string message)
    {
        Logs.Add(new LogEntry(level, message));
        while (Logs.Count > 400)
        {
            Logs.RemoveAt(0);
        }
    }

    protected void ClearLog()
    {
        Logs.Clear();
    }

    [RelayCommand]
    private void ClearLogEntries()
    {
        ClearLog();
    }

    partial void OnIsBusyChanged(bool value)
    {
        OnBusyStateChanged();
    }

    partial void OnProgressChanged(double value)
    {
        OnPropertyChanged(nameof(ProgressText));
    }

    protected virtual void OnBusyStateChanged()
    {
    }

    private void OnLogsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasLogs));
    }
}
