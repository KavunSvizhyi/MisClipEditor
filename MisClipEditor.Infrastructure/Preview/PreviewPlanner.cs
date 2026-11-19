using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Preview
{
    internal static class PreviewPlanner
    {
        private sealed record Layered(int Layer, PreviewClip Clip);

        public static PreviewClip? ClipAt(VideoProject project, TimeSpan time) =>
            Visible(Snapshot(project), time);

        public static IReadOnlyList<PreviewSegment> Plan(VideoProject project, TimeSpan from, TimeSpan to)
        {
            if (from >= to) return [];

            var clips = Snapshot(project);

            var points = new SortedSet<TimeSpan> { from, to };
            foreach (var layered in clips)
            {
                var clip = layered.Clip;
                if (clip.TimelineStart > from && clip.TimelineStart < to) points.Add(clip.TimelineStart);
                if (clip.TimelineEnd > from && clip.TimelineEnd < to) points.Add(clip.TimelineEnd);
            }

            var segments = new List<PreviewSegment>();
            TimeSpan? previous = null;

            foreach (var point in points)
            {
                if (previous is { } start)
                {
                    var clip = Visible(clips, start);

                    if (segments.Count > 0 && ReferenceEquals(segments[^1].Clip, clip))
                        segments[^1] = segments[^1] with { End = point };
                    else
                        segments.Add(new PreviewSegment(start, point, clip));
                }

                previous = point;
            }

            return segments;
        }

        private static List<Layered> Snapshot(VideoProject project)
        {
            var result = new List<Layered>();
            var tracks = project.Timeline.Tracks;

            for (var i = 0; i < tracks.Count; i++)
            {
                if (tracks[i].Kind != TrackKind.Video) continue;

                foreach (var clip in tracks[i].Clips)
                {
                    var asset = project.GetAsset(clip.AssetId);
                    result.Add(new Layered(i, new PreviewClip(
                        asset.FilePath, clip.TimelineStart, clip.TimelineEnd, clip.SourceIn,
                        clip.Effects.ToArray())));
                }
            }

            return result;
        }

        private static PreviewClip? Visible(List<Layered> clips, TimeSpan time) =>
            clips
                .Where(l => l.Clip.TimelineStart <= time && time < l.Clip.TimelineEnd)
                .OrderBy(l => l.Layer)
                .Select(l => l.Clip)
                .FirstOrDefault();
    }
}
