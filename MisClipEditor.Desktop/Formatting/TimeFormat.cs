using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Formatting
{
    public static class TimeFormat
    {
        public static string Short(TimeSpan time)
        {
            var total = (long)Math.Max(time.TotalSeconds, 0);
            var hours = total / 3600;
            var minutes = total % 3600 / 60;
            var seconds = total % 60;

            return hours > 0
                ? $"{hours}:{minutes:00}:{seconds:00}"
                : $"{minutes}:{seconds:00}";
        }

        public static string Precise(TimeSpan time)
        {
            var centis = (long)(Math.Max(time.TotalMilliseconds, 0) / 10);
            var total = centis / 100;
            var fraction = centis % 100;
            var hours = total / 3600;
            var minutes = total % 3600 / 60;
            var seconds = total % 60;

            return hours > 0
                ? $"{hours}:{minutes:00}:{seconds:00}.{fraction:00}"
                : $"{minutes}:{seconds:00}.{fraction:00}";
        }
    }
}
