using MisClipEditor.Domain.Projects;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure
{
    internal static class KeyframeExpression
    {
        public static string Build(IReadOnlyList<Keyframe> keys, Func<Keyframe, double> value, string variable, double shift = 0)
        {
            var last = keys.Count - 1;
            var expression = Sign(value(keys[last]));

            for (var i = last - 1; i >= 0; i--)
            {
                var start = keys[i].Time.TotalSeconds - shift;
                var end = keys[i + 1].Time.TotalSeconds - shift;
                var from = value(keys[i]);
                var delta = value(keys[i + 1]) - from;
                var rate = 1 / Math.Max(end - start, 0.001);

                var progress = $"clip(({variable}-{Sign(start)})*{Num(rate)},0,1)";

                var segment = Math.Abs(delta) < 1e-9 || keys[i].Easing == Easing.Hold
                    ? Sign(from)
                    : $"{Sign(from)}+{Sign(delta)}*{Eased(keys[i].Easing, progress)}";

                expression = $"if(lt({variable},{Sign(end)}),{segment},{expression})";
            }

            return expression;
        }

        private static string Eased(Easing easing, string progress)
        {
            return easing switch
            {
                Easing.EaseIn => $"(1-cos(PI/2*{progress}))",
                Easing.EaseOut => $"sin(PI/2*{progress})",
                Easing.EaseInOut => $"(0.5-0.5*cos(PI*{progress}))",
                _ => progress
            };
        }

        private static string Sign(double value) => value < 0 ? $"({Num(value)})" : Num(value);
    }
}
