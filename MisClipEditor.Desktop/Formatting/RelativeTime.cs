using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Formatting
{
    public static class RelativeTime
    {
        public static string Format(DateTimeOffset time)
        {
            var local = time.LocalDateTime;
            var today = DateTime.Today;

            return local.Date == today ? $"Today, {local:HH:mm}"
                : local.Date == today.AddDays(-1) ? $"Yesterday, {local:HH:mm}"
                : local.ToString("dd.MM.yyyy");
        }
    }
}
