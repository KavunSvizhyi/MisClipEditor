using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Desktop.Composition;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels;
using MisClipEditor.Desktop.Views;
using AvaloniaApplication = Avalonia.Application;

namespace MisClipEditor.Desktop;

public partial class App : AvaloniaApplication
{
    private ServiceProvider? _provider;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        _provider = AppBootstrapper.Build();
        _provider.GetRequiredService<IThemeService>().Apply();
        _provider.GetRequiredService<ProxyCoordinator>().Start();
        _provider.GetRequiredService<IAutosaveService>().Start();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = _provider.GetRequiredService<MainWindowViewModel>()
            };
            desktop.Exit += (_, _) => _provider.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }
}