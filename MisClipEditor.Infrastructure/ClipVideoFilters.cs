using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure
{
    internal static class ClipVideoFilters
    {
        private const double Epsilon = 1e-9;

        private sealed record Motion(
            double X, double Y, double Scale, double Rotation, double Opacity,
            bool XAnimated, bool YAnimated, bool ScaleAnimated, bool RotationAnimated, bool OpacityAnimated)
        {
            public static Motion From(ClipTransform fixedPart, IReadOnlyList<Keyframe> keys)
            {
                var start = keys.Count > 0 ? keys[0].ApplyTo(fixedPart) : fixedPart;

                return new Motion(
                    start.X, start.Y, start.Scale, start.Rotation, start.Opacity,
                    Varies(keys, k => k.X), Varies(keys, k => k.Y), Varies(keys, k => k.Scale),
                    Varies(keys, k => k.Rotation), Varies(keys, k => k.Opacity));
            }

            private static bool Varies(IReadOnlyList<Keyframe> keys, Func<Keyframe, double> value) =>
                keys.Count > 1 && keys.Max(value) - keys.Min(value) > Epsilon;
        }

        public static string Chain(
            IReadOnlyList<ClipEffect> effects, TimeSpan clipDuration, ClipTransform transform,
            IReadOnlyList<Keyframe> keyframes, int width, int height, double? fps,
            TimeSpan offset, TimeSpan placeAt, bool hasAlpha = false, double speed = 1,
            TimeSpan headPad = default, TimeSpan tailPad = default)
        {
            var motion = Motion.From(transform, keyframes);
            var lead = offset < TimeSpan.Zero ? -offset : TimeSpan.Zero;
            var f = new List<string>
            {
                Math.Abs(speed - 1) < Epsilon ? "setpts=PTS-STARTPTS" : $"setpts=(PTS-STARTPTS)/{Num(speed)}"
            };

            if (fps is { } rate)
                f.Add($"fps={Num(rate)}");

            if (headPad > TimeSpan.Zero || tailPad > TimeSpan.Zero)
                f.Add($"tpad=start_mode=clone:start_duration={Sec(headPad)}:stop_mode=clone:stop_duration={Sec(tailPad)}");

            f.Add($"scale={width}:{height}:force_original_aspect_ratio=decrease:force_divisible_by=2");

            if (transform.FlipHorizontal) f.Add("hflip");
            if (transform.FlipVertical) f.Add("vflip");

            if (transform.HasCrop)
            {
                var (l, t, r, b) = (Num(transform.CropLeft), Num(transform.CropTop),
                                    Num(transform.CropRight), Num(transform.CropBottom));

                f.Add($"crop=w='max(2,2*trunc(iw*(1-{l}-{r})/2))':h='max(2,2*trunc(ih*(1-{t}-{b})/2))'" +
                      $":x='2*trunc(iw*{l}/2)':y='2*trunc(ih*{t}/2)'");
            }

            if (!motion.ScaleAnimated && Math.Abs(motion.Scale - 1) > Epsilon)
            {
                var s = Num(motion.Scale);
                f.Add($"scale=w='max(2,trunc(iw*{s}/2)*2)':h='max(2,trunc(ih*{s}/2)*2)'");
            }

            f.Add("setsar=1");
            f.Add(hasAlpha ? "format=yuva420p" : "format=yuv420p");

            foreach (var c in effects.OfType<ColorAdjustEffect>())
                f.Add($"eq=brightness={Num(c.Brightness)}:contrast={Num(c.Contrast)}:saturation={Num(c.Saturation)}");

            if (offset > TimeSpan.Zero)
                f.Add($"setpts=PTS+{Sec(offset)}/TB");

            AddRotationAndOpacity(f, motion, keyframes, lead);
            AddFades(f, effects, clipDuration, lead);

            if (motion.ScaleAnimated)
            {
                var scale = KeyframeExpression.Build(keyframes, k => k.Scale, "t", -lead.TotalSeconds);
                f.Add($"scale=w='max(2,trunc(iw*({scale})/2)*2)':h='max(2,trunc(ih*({scale})/2)*2)':eval=frame");
            }

            f.Add($"setpts=PTS-STARTPTS+{Sec(placeAt)}/TB");

            return string.Join(",", f);
        }

        public static string Overlay(
            ClipTransform transform, IReadOnlyList<Keyframe> keyframes, TimeSpan placeAt, TimeSpan offset)
        {
            var motion = Motion.From(transform, keyframes);

            var shift = (offset - placeAt).TotalSeconds;

            var x = motion.XAnimated ? KeyframeExpression.Build(keyframes, k => k.X, "t", shift) : Num(motion.X);
            var y = motion.YAnimated ? KeyframeExpression.Build(keyframes, k => k.Y, "t", shift) : Num(motion.Y);

            return $"overlay=x='(W-w)/2+({x})*W':y='(H-h)/2+({y})*H':eof_action=pass:format=auto";
        }

        private static void AddRotationAndOpacity(
            List<string> f, Motion motion, IReadOnlyList<Keyframe> keyframes, TimeSpan lead)
        {
            var rotated = motion.RotationAnimated || Math.Abs(motion.Rotation) > Epsilon;
            var translucent = motion.OpacityAnimated || motion.Opacity < 1 - Epsilon;
            if (!rotated && !translucent) return;

            var shift = -lead.TotalSeconds;

            f.Add("format=rgba");  

            if (motion.RotationAnimated)
            {
                var degrees = KeyframeExpression.Build(keyframes, k => k.Rotation, "t", shift);
                f.Add($"rotate=a='({degrees})*PI/180':ow='2*trunc(hypot(iw,ih)/2)':oh='2*trunc(hypot(iw,ih)/2)':c=black@0");
            }
            else if (rotated)
            {
                var angle = Num(motion.Rotation * Math.PI / 180);
                f.Add($"rotate=a={angle}:ow='2*trunc(rotw({angle})/2)':oh='2*trunc(roth({angle})/2)':c=black@0");
            }

            if (motion.OpacityAnimated)
            {
                var opacity = KeyframeExpression.Build(keyframes, k => k.Opacity, "T", shift);
                f.Add("format=gbrap");
                f.Add($"geq=r='r(X,Y)':g='g(X,Y)':b='b(X,Y)':a='alpha(X,Y)*({opacity})'");
            }
            else if (translucent)
            {
                f.Add($"colorchannelmixer=aa={Num(motion.Opacity)}");
            }
        }

        private static void AddFades(
            List<string> f, IReadOnlyList<ClipEffect> effects, TimeSpan clipDuration, TimeSpan lead)
        {
            var fadeIns = effects.OfType<FadeInEffect>().ToList();
            var fadeOuts = effects.OfType<FadeOutEffect>().ToList();
            if (fadeIns.Count + fadeOuts.Count == 0) return;

            f.Add("format=yuva420p");

            foreach (var e in fadeIns)
                f.Add($"fade=t=in:st={Sec(lead)}:d={Sec(Clamp(e.Duration, clipDuration))}:alpha=1");

            foreach (var e in fadeOuts)
            {
                var d = Clamp(e.Duration, clipDuration);
                f.Add($"fade=t=out:st={Sec(clipDuration - d + lead)}:d={Sec(d)}:alpha=1");
            }
        }

        private static TimeSpan Clamp(TimeSpan fade, TimeSpan clipDuration) =>
            fade > clipDuration ? clipDuration : fade;
    }
}
