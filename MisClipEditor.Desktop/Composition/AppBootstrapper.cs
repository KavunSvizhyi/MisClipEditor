using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Application;
using MisClipEditor.Infrastructure;

namespace MisClipEditor.Desktop.Composition
{
    public static class AppBootstrapper
    {
        public static ServiceProvider Build()
        {
            var services = new ServiceCollection();

            var ffmpegDir = Path.Combine(AppContext.BaseDirectory, "ffmpeg");

            services
                .AddApplication()
                .AddInfrastructure(Directory.Exists(ffmpegDir) ? ffmpegDir : null)
                .AddPresentation();

            return services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateOnBuild = true,   // помилки реєстрації видно одразу при старті
                ValidateScopes = true
            });
        }
    }
}
