using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Settings;
using MisClipEditor.Desktop.Views.Settings;

namespace MisClipEditor.Desktop.Services
{
    public sealed class SettingsWindowService(IServiceProvider services) : ISettingsWindowService
    {
        public async Task ShowAsync()
        {
            if (AppWindow.Main is not { } owner) return;

            var window = new SettingsWindow { DataContext = services.GetRequiredService<SettingsViewModel>() };
            await window.ShowDialog(owner);
        }
    }
}
