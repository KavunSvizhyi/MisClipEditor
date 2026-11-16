using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Desktop.ViewModels;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Composition
{
    public static class ViewModelRegistration
    {
        public static IServiceCollection AddPresentation(this IServiceCollection services)
        {
            services.AddSingleton<MainWindowViewModel>();
            return services;
        }
    }
}
