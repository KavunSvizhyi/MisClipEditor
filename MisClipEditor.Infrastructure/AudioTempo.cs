using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure
{
    internal static class AudioTempo
    {
        public static IEnumerable<string> Filters(double speed)
        {
            if (Math.Abs(speed - 1) < 1e-9) yield break;

            var remaining = speed;

            while (remaining < 0.5)
            {
                yield return "atempo=0.5";
                remaining /= 0.5;
            }

            while (remaining > 2)
            {
                yield return "atempo=2";
                remaining /= 2;
            }

            yield return $"atempo={Num(remaining)}";
        }
    }
}
