using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using ChunithmAssetsTools.Gui.Services;
using ChunithmAssetsTools.Gui.ViewModels;
using ChunithmAssetsTools.Gui.Views;

namespace ChunithmAssetsTools.Gui;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var settings = UserSettings.Load();
            RequestedThemeVariant = settings.DarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;

            var dialogs = new DialogService(settings);
            var viewModel = new MainWindowViewModel(dialogs, settings);
            var window = new MainWindow
            {
                DataContext = viewModel,
            };
            dialogs.Owner = window;
            desktop.MainWindow = window;

            if (desktop.Args is { Length: > 0 } args)
            {
                window.Opened += async (_, _) => await viewModel.HandleStartupArgsAsync(args);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
