using System.Globalization;

namespace MisClipEditor.Infrastructure
{
    internal static class FFmpegFormat
    {
        public static string Num(double value)
        {
            return value.ToString("0.######", CultureInfo.InvariantCulture);
        }

        public static string Sec(TimeSpan time) => Num(time.TotalSeconds);

        public static TimeSpan Scaled(TimeSpan time, double factor)
        {
            return TimeSpan.FromTicks((long)Math.Round(time.Ticks * factor));
        }
    }
}
