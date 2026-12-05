using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;

namespace MisClipEditor.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddSingleton<ProjectSession>();

            services.AddSingleton<ProjectService>();
            services.AddSingleton<MediaService>();
            services.AddSingleton<TrackService>();
            services.AddSingleton<ClipService>();
            services.AddSingleton<ProjectHistory>();
            services.AddSingleton<ClipClipboard>();
            services.AddSingleton<AudioExtractionService>();

            return services;
        }
    }
}
