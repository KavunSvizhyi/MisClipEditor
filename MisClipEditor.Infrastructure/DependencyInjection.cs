using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Infrastructure.Media;
using MisClipEditor.Infrastructure.Persistence;
using MisClipEditor.Infrastructure.Preview;
using MisClipEditor.Infrastructure.Rendering;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services, string? ffmpegBinaryFolder = null)
        {
            if (!string.IsNullOrWhiteSpace(ffmpegBinaryFolder))
                FFmpegLocation.Apply(ffmpegBinaryFolder);

            services.AddSingleton<IMediaAnalyzer, FFMpegCoreMediaAnalyzer>();
            services.AddSingleton<IThumbnailGenerator, FFMpegCoreThumbnailGenerator>();
            services.AddSingleton<FFmpegFilterGraphBuilder>();
            services.AddSingleton<IVideoRenderer, FFMpegCoreVideoRenderer>();
            services.AddSingleton<IProjectRepository, JsonProjectRepository>();
            services.AddSingleton<IPreviewService, FFmpegPreviewService>();
            services.AddSingleton<IAudioPreviewService, NAudioPreviewService>();
            services.AddSingleton<IProjectSnapshotter, JsonProjectSnapshotter>();
            services.AddSingleton<IFFmpegToolchain, FFmpegToolchain>();
            services.AddSingleton<IProxyService, FFmpegProxyService>();
            services.AddSingleton<IAudioExtractor, FFmpegAudioExtractor>();
            services.AddSingleton<IVideoFrameStreamer, FFmpegVideoFrameStreamer>();

            return services;
        }
    }
}
