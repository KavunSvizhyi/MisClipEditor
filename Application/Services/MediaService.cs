using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Projects;
using MisClipEditor.Domain.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Services
{
    public sealed class MediaService(IMediaAnalyzer analyzer, ProjectSession session)
    {
        public async Task<MediaAsset> ImportAsync(string filePath, CancellationToken ct = default)
        {
            var info = await analyzer.AnalyzeAsync(filePath, ct);
            var asset = new MediaAsset(
                filePath, 
                info.Kind, 
                info.Duration, 
                info.Width, 
                info.Height, 
                info.FrameRate, 
                info.HasAudio);

            var result = session.Require().ImportAsset(asset);
            session.NotifyChanged(description: "Import file");
            return result;
        }

        public void Remove(Guid assetId)
        {
            session.Require().RemoveAsset(assetId);
            session.NotifyChanged(description: "Remove file from project");
        }

        public async Task<MediaAsset> RelinkAsync(Guid assetId, string filePath, CancellationToken ct = default)
        {
            var info = await analyzer.AnalyzeAsync(filePath, ct);

            var asset = session.Require().RelinkAsset(
                assetId, filePath, info.Kind, info.Duration, info.Width, info.Height, info.FrameRate, info.HasAudio);

            session.NotifyChanged(description: "Relink media file");
            return asset;
        }
    }
}
