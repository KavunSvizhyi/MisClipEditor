using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Export;
using MisClipEditor.Desktop.Views.Export;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public sealed class ExportDialogService(IServiceProvider services) : IExportDialogService
    {
        public async Task ShowAsync()
        {
            if (AppWindow.Main is not { } owner) return;

            var window = new ExportWindow { DataContext = services.GetRequiredService<ExportViewModel>() };
            await window.ShowDialog(owner);
        }
    }
}
