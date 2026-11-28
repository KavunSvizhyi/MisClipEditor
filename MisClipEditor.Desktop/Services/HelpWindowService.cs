using Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Help;
using MisClipEditor.Desktop.Views.Help;

namespace MisClipEditor.Desktop.Services
{
    public sealed class HelpWindowService(IServiceProvider services) : IHelpWindowService
    {
        private HelpWindow? _window;

        public void Show(HelpPage page = HelpPage.Guide)
        {
            if (AppWindow.Main is not { } owner) return;

            if (_window is { DataContext: HelpViewModel existing })
            {
                existing.Select(page);

                if (_window.WindowState == WindowState.Minimized)
                    _window.WindowState = WindowState.Normal;

                _window.Activate();
                return;
            }

            var viewModel = services.GetRequiredService<HelpViewModel>();
            viewModel.Select(page);
            viewModel.Start();

            var window = new HelpWindow { DataContext = viewModel };
            window.Closed += (_, _) =>
            {
                _window = null;
                viewModel.Dispose();  
            };
            _window = window;

            window.Show(owner);
        }
    }
}
