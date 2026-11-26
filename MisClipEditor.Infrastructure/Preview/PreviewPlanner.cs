using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Preview
{
    internal sealed record PreviewClip(
        Guid Id,
        string Path,
        TimeSpan TimelineStart,
        TimeSpan TimelineEnd,
        TimeSpan SourceIn,
        IReadOnlyList<ClipEffect> Effects,
        ClipTransform Transform,
        IReadOnlyList<Keyframe> Keyframes,
        bool IsStill,
        double Speed)
    {
        public TimeSpan Duration => TimelineEnd - TimelineStart;
    }

    internal sealed record PreviewSegment(TimeSpan Start, TimeSpan End, IReadOnlyList<PreviewClip> Clips);

    internal static class PreviewPlanner
    {
        private sealed record Layered(int Layer, PreviewClip Clip);

        public static IReadOnlyList<PreviewSegment> Plan(
            VideoProject project, TimeSpan from, TimeSpan to, IObjectImageProvider objects, IProxyService proxies)
        {
            if (from >= to) return [];

            var clips = Snapshot(project, objects, proxies);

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
                    var visible = Visible(clips, start);

                    if (segments.Count > 0 &&
                        segments[^1].Clips.SequenceEqual(visible, ReferenceEqualityComparer.Instance))
                        segments[^1] = segments[^1] with { End = point };
                    else
                        segments.Add(new PreviewSegment(start, point, visible));
                }

                previous = point;
            }

            return segments;
        }

        public static IReadOnlyList<PreviewClip> ClipsAt(
            VideoProject project, TimeSpan time, IObjectImageProvider objects, IProxyService proxies) =>
            Visible(Snapshot(project, objects, proxies), time);

        private static List<Layered> Snapshot(
            VideoProject project, IObjectImageProvider objects, IProxyService proxies)
        {
            var result = new List<Layered>();
            var tracks = project.Timeline.Tracks;

            for (var i = 0; i < tracks.Count; i++)
            {
                if (tracks[i].Kind == TrackKind.Audio) continue;

                foreach (var clip in tracks[i].Clips)
                {
                    string path;
                    bool still;

                    if (clip.Content is { } content)
                    {
                        path = objects.GetImagePath(content);
                        still = true;
                    }
                    else
                    {
                        var asset = project.GetAsset(clip.AssetId);

                        path = proxies.Resolve(asset) ?? asset.FilePath;
                        still = asset.IsStill;
                    }

                    result.Add(new Layered(i, new PreviewClip(
                        clip.Id, path, clip.TimelineStart, clip.TimelineEnd, clip.SourceIn,
                        clip.Effects.ToArray(), clip.Transform, clip.Keyframes.ToArray(), still, clip.Speed)));
                }
            }

            return result;
        }

        private static IReadOnlyList<PreviewClip> Visible(List<Layered> clips, TimeSpan time) =>
            clips
                .Where(l => l.Clip.TimelineStart <= time && time < l.Clip.TimelineEnd)
                .OrderByDescending(l => l.Layer)   
                .Select(l => l.Clip)
                .ToList();
    }
}
