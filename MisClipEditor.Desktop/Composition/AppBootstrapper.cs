using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Application;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Infrastructure;

namespace MisClipEditor.Desktop.Composition
{
    public static class AppBootstrapper
    {
        public static ServiceProvider Build()
        {
            var settings = new JsonSettingsService();

            var ffmpegFolder = settings.Current.FfmpegFolder is { Length: > 0 } custom && Directory.Exists(custom)
                ? custom
                : AppPaths.BundledFfmpegFolder;

            var services = new ServiceCollection();

            services
                .AddSingleton<ISettingsService>(settings)
                .AddApplication()
                .AddInfrastructure(ffmpegFolder)
                .AddPresentation();

            return services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true
            });
        }
    }
}
