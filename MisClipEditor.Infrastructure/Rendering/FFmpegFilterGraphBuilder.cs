using MisClipEditor.Application.Rendering;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Rendering
{
    public sealed class FFmpegFilterGraphBuilder
    {
        private const int AudioSampleRate = 48000;

        public FFmpegRenderPlan Build(RenderRequest request)
        {
            var project = request.Project;
            var s = request.Settings;
            Validate(s);

            var total = project.Timeline.Duration;
            if (total <= TimeSpan.Zero)
                throw new InvalidOperationException("Timeline is empty.");

            var inputs = new List<FFmpegInput>();
            var chains = new List<string>();
            var audioLabels = new List<string>();

            chains.Add($"color=c=black:s={s.Width}x{s.Height}:r={Num(s.FrameRate)}:d={Sec(total)}[vbase]");
            var current = "vbase";
            var layer = 0;

            foreach (var track in project.Timeline.Tracks.Reverse())
            {
                foreach (var clip in track.Clips)
                {
                    var asset = project.GetAsset(clip.AssetId);

                    var index = inputs.Count;
                    inputs.Add(new FFmpegInput(asset.FilePath, clip.SourceIn, clip.Duration));

                    if (track.Kind == TrackKind.Video)
                    {
                        chains.Add($"[{index}:v]{VideoChain(clip, s)}[v{index}]");

                        var next = $"vmix{layer++}";
                        chains.Add($"[{current}][v{index}]overlay=eof_action=pass:format=auto[{next}]");
                        current = next;
                    }

                    if (!track.IsMuted && asset.HasAudio)
                    {
                        chains.Add($"[{index}:a]{AudioChain(clip)}[a{index}]");
                        audioLabels.Add($"a{index}");
                    }
                }
            }

            chains.Add($"[{current}]format=yuv420p[vout]");

            var silence = $"anullsrc=r={AudioSampleRate}:cl=stereo,atrim=duration={Sec(total)}";
            if (audioLabels.Count == 0)
            {
                chains.Add($"{silence}[aout]");
            }
            else
            {
                chains.Add($"{silence}[abase]");
                var labels = string.Concat(audioLabels.Select(l => $"[{l}]"));
                chains.Add($"[abase]{labels}amix=inputs={audioLabels.Count + 1}:normalize=0:duration=longest[aout]");
            }

            return new FFmpegRenderPlan(inputs, string.Join(";", chains), total);
        }

        private static string VideoChain(Clip clip, RenderSettings s)
        {
            var f = new List<string>
        {
            "setpts=PTS-STARTPTS",
            $"scale={s.Width}:{s.Height}:force_original_aspect_ratio=decrease",
            $"pad={s.Width}:{s.Height}:(ow-iw)/2:(oh-ih)/2:black",
            "setsar=1",
            $"fps={Num(s.FrameRate)}",
            "format=yuv420p"
        };

            foreach (var c in clip.Effects.OfType<ColorAdjustEffect>())
                f.Add($"eq=brightness={Num(c.Brightness)}:contrast={Num(c.Contrast)}:saturation={Num(c.Saturation)}");

            var fadeIns = clip.Effects.OfType<FadeInEffect>().ToList();
            var fadeOuts = clip.Effects.OfType<FadeOutEffect>().ToList();
            if (fadeIns.Count + fadeOuts.Count > 0)
            {
                f.Add("format=yuva420p");
                foreach (var e in fadeIns)
                    f.Add($"fade=t=in:st=0:d={Sec(Clamp(e.Duration, clip))}:alpha=1");
                foreach (var e in fadeOuts)
                {
                    var d = Clamp(e.Duration, clip);
                    f.Add($"fade=t=out:st={Sec(clip.Duration - d)}:d={Sec(d)}:alpha=1");
                }
            }
            
            f.Add($"setpts=PTS+{Sec(clip.TimelineStart)}/TB");
            return string.Join(",", f);
        }

        private static string AudioChain(Clip clip)
        {
            var f = new List<string>
        {
            "asetpts=PTS-STARTPTS",
            $"aresample={AudioSampleRate}",
            "aformat=sample_fmts=fltp:channel_layouts=stereo"
        };

            if (Math.Abs(clip.Volume - 1.0) > 1e-9)
                f.Add($"volume={Num(clip.Volume)}");

            foreach (var e in clip.Effects.OfType<FadeInEffect>())
                f.Add($"afade=t=in:st=0:d={Sec(Clamp(e.Duration, clip))}");
            foreach (var e in clip.Effects.OfType<FadeOutEffect>())
            {
                var d = Clamp(e.Duration, clip);
                f.Add($"afade=t=out:st={Sec(clip.Duration - d)}:d={Sec(d)}");
            }

            var delayMs = (long)Math.Round(clip.TimelineStart.TotalMilliseconds);
            f.Add($"adelay={delayMs}|{delayMs}");
            return string.Join(",", f);
        }

        private static TimeSpan Clamp(TimeSpan fade, Clip clip) =>
            fade > clip.Duration ? clip.Duration : fade;

        private static void Validate(RenderSettings s)
        {
            if (s.Width <= 0 || s.Height <= 0 || s.Width % 2 != 0 || s.Height % 2 != 0)
                throw new ArgumentException("Width and height values should be positive.");
            if (s.FrameRate <= 0)
                throw new ArgumentException("Framerate should be larger then 0.");
            if (s.Crf is < 0 or > 51)
                throw new ArgumentException("CRF should be in range [0; 51].");
        }
    }
}
