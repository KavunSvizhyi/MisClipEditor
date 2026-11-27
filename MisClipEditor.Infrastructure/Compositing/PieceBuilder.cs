using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Compositing
{
    internal static class PieceBuilder
    {
        public static List<VisualPiece> Build(VideoProject project, Func<Clip, (string Path, bool Still)> resolve)
        {
            var result = new List<VisualPiece>();
            var tracks = project.Timeline.Tracks;

            for (var i = tracks.Count - 1; i >= 0; i--)
            {
                var track = tracks[i];
                if (track.Kind == TrackKind.Audio) continue;

                var links = project.GetTransitionLinks(track);
                var incoming = links.ToDictionary(l => l.To.Id);
                var outgoing = links.ToDictionary(l => l.From.Id);

                foreach (var clip in track.Clips)
                {
                    var soloStart = incoming.TryGetValue(clip.Id, out var inLink) ? inLink.End : clip.TimelineStart;
                    var soloEnd = outgoing.TryGetValue(clip.Id, out var outLink) ? outLink.Start : clip.TimelineEnd;

                    if (soloEnd > soloStart)
                        result.Add(Make(project, clip, resolve, soloStart, soloEnd, PieceRole.Solo, null));

                    if (outLink is null) continue;

                    result.Add(Make(project, outLink.From, resolve, outLink.Start, outLink.End, PieceRole.From, outLink));
                    result.Add(Make(project, outLink.To, resolve, outLink.Start, outLink.End, PieceRole.To, outLink));
                }
            }

            return result;
        }

        private static VisualPiece Make(
            VideoProject project, Clip clip, Func<Clip, (string Path, bool Still)> resolve,
            TimeSpan start, TimeSpan end, PieceRole role, TransitionLink? link)
        {
            var (path, still) = resolve(clip);
            var limit = clip.IsObject ? MediaAsset.MaxStillDuration : project.GetAsset(clip.AssetId).SourceLimit;

            return new VisualPiece(
                clip.Id, path, still, clip.Speed, clip.SourceIn, limit, clip.TimelineStart, clip.Duration,
                clip.Effects.ToArray(), clip.Transform, clip.Keyframes.ToArray(),
                start, end, role,
                link?.To.Id ?? default, link?.Type ?? default, link?.Duration ?? default);
        }
    }
}
