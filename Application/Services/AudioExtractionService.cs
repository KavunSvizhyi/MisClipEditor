using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Projects;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Services
{
    public sealed class AudioExtractionService(IAudioExtractor extractor, IMediaAnalyzer analyzer, ProjectSession session)
    {
        public async Task<IReadOnlyList<Clip>> ExtractAsync(IReadOnlyList<ClipRef> targets, CancellationToken ct = default)
        {
            var project = session.Require();
            var projectId = project.Id;

            var sources = targets
                .Select(t => project.CheckAudioExtraction(t.TrackId, t.ClipId))
                .DistinctBy(a => a.Id)
                .ToList();

            var audioBySource = new Dictionary<Guid, MediaAsset>();

            foreach (var source in sources)
            {
                var path = await extractor.ExtractAsync(source.FilePath, ct);
                var info = await analyzer.AnalyzeAsync(path, ct);

                if (info.Kind != MediaKind.Audio || !info.HasAudio)
                    throw new InvalidOperationException("The extracted file contains no audio.");

                audioBySource[source.Id] = new MediaAsset(path, MediaKind.Audio, info.Duration, 0, 0, 0, hasAudio: true);
            }

            var current = session.Require();
            if (current.Id != projectId)
                throw new DomainException("The project was closed during the extraction.");

            var items = new List<AudioExtraction>();
            foreach (var target in targets)
            {
                var source = current.CheckAudioExtraction(target.TrackId, target.ClipId);

                if (!audioBySource.TryGetValue(source.Id, out var audio))
                    throw new DomainException("The clips changed during the extraction. Try again.");

                items.Add(new AudioExtraction(target.TrackId, target.ClipId, audio));
            }

            var created = current.ExtractAudio(items);
            session.NotifyChanged(description: "Extract audio");
            return created;
        }
    }
}
