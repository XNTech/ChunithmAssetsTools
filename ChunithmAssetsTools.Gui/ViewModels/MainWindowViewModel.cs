using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Styling;
using ChunithmAssetsTools.Gui.Models;
using ChunithmAssetsTools.Gui.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChunithmAssetsTools.Gui.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly UserSettings _settings;

    [ObservableProperty]
    private PageViewModelBase _currentPage = null!;

    [ObservableProperty]
    private NavigationItem? _selectedNavigation;

    [ObservableProperty]
    private bool _isDarkTheme;

    public MainWindowViewModel(DialogService dialogs, UserSettings settings)
    {
        _settings = settings;
        _isDarkTheme = settings.DarkTheme;

        var extract = new ExtractViewModel(dialogs);
        var patch = new PatchViewModel(dialogs);
        var analyze = new AnalyzeViewModel(dialogs);
        var about = new AboutViewModel();

        ExtractPage = extract;
        PatchPage = patch;
        AnalyzePage = analyze;
        AboutPage = about;

        Navigation =
        [
            new NavigationItem(extract, AppIcons.Extract),
            new NavigationItem(patch, AppIcons.Patch),
            new NavigationItem(analyze, AppIcons.Analyze),
            new NavigationItem(about, ResolveIcon("IconInfo", AppIcons.About)),
        ];

        CurrentPage = extract;
        SelectedNavigation = Navigation[0];
    }

    public ObservableCollection<NavigationItem> Navigation { get; }

    public ExtractViewModel ExtractPage { get; }

    public PatchViewModel PatchPage { get; }

    public AnalyzeViewModel AnalyzePage { get; }

    public AboutViewModel AboutPage { get; }

    public string AppName => "Chunithm Assets Tools";

    public string AppTagline => "AFB / SVO 资源工具箱";

    public string VersionText => AppInfo.DisplayVersion;

    public string ThemeToggleText => IsDarkTheme ? "切换到浅色主题" : "切换到深色主题";

    /// <summary>Icon of the theme the toggle switches to, matching <see cref="ThemeToggleText"/>.</summary>
    public Avalonia.Media.Geometry ThemeIcon => IsDarkTheme ? AppIcons.Sun : AppIcons.Moon;

    public Task HandleDropAsync(IReadOnlyList<string> paths) => CurrentPage.HandleDropAsync(paths);

    public Task HandleStartupPathsAsync(IReadOnlyList<string> paths) => HandleStartupArgsAsync(paths.ToArray());

    /// <summary>
    /// Routes command-line arguments. Supported forms:
    /// "file.afb" / "folder", "--patch source.afb modified.dds", "--analyze folder",
    /// and "--extract paths...".
    /// </summary>
    public async Task HandleStartupArgsAsync(string[] args)
    {
        if (args.Length == 0)
        {
            return;
        }

        var command = args[0].ToLowerInvariant();
        if (command is "--analyze" or "-a")
        {
            if (args.Length >= 2 && Directory.Exists(args[1]))
            {
                SelectPage(AnalyzePage);
                await AnalyzePage.AnalyzeInitialAsync(args[1]);
            }

            return;
        }

        if (command is "--patch" or "-p")
        {
            if (args.Length >= 3)
            {
                SelectPage(PatchPage);
                await PatchPage.LoadInitialAsync(args[1], args[2]);
            }

            return;
        }

        var explicitExtract = command is "--extract" or "-e";
        var paths = explicitExtract ? args.Skip(1).ToArray() : args;
        var container = paths.FirstOrDefault(path =>
            File.Exists(path)
            && (path.EndsWith(".afb", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".svo", StringComparison.OrdinalIgnoreCase)));
        var dds = paths.FirstOrDefault(path =>
            File.Exists(path) && path.EndsWith(".dds", StringComparison.OrdinalIgnoreCase));

        if (!explicitExtract && !string.IsNullOrWhiteSpace(container) && !string.IsNullOrWhiteSpace(dds))
        {
            SelectPage(PatchPage);
            await PatchPage.LoadInitialAsync(container, dds);
            return;
        }

        SelectPage(ExtractPage);
        await ExtractPage.HandleDropAsync(paths);
    }

    private void SelectPage(PageViewModelBase page)
    {
        var item = Navigation.FirstOrDefault(entry => ReferenceEquals(entry.Page, page));
        if (item is not null && !ReferenceEquals(SelectedNavigation, item))
        {
            SelectedNavigation = item;
        }
        else
        {
            CurrentPage = page;
            page.OnNavigatedTo();
        }
    }

    /// <summary>
    /// Takes an icon from Assets/Icons.axaml when it is loaded, so items created in
    /// code can use the same geometry as the views without duplicating the path data.
    /// </summary>
    private static Avalonia.Media.Geometry ResolveIcon(string resourceKey, Avalonia.Media.Geometry fallback)
    {
        return Application.Current?.TryGetResource(resourceKey, null, out var value) == true
               && value is Avalonia.Media.Geometry geometry
            ? geometry
            : fallback;
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = IsDarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
        }

        _settings.DarkTheme = IsDarkTheme;
        _settings.Save();
    }

    partial void OnSelectedNavigationChanged(NavigationItem? value)
    {
        if (value is not null)
        {
            CurrentPage = value.Page;
            value.Page.OnNavigatedTo();
        }
    }

    partial void OnIsDarkThemeChanged(bool value)
    {
        OnPropertyChanged(nameof(ThemeToggleText));
        OnPropertyChanged(nameof(ThemeIcon));
    }
}
