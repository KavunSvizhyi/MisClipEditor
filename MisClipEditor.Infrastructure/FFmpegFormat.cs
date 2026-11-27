using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MisClipEditor.Infrastructure
{
    internal static class FFmpegFormat
    {
        public static string Num(double value) =>
            value.ToString("0.######", CultureInfo.InvariantCulture);

        public static string Sec(TimeSpan time) => Num(time.TotalSeconds);

        public static TimeSpan Scaled(TimeSpan time, double factor) =>
            TimeSpan.FromTicks((long)Math.Round(time.Ticks * factor));
    }
}
