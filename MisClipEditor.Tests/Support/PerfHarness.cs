using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace MisClipEditor.Tests.Support
{
    internal static class PerfHarness
    {
        private static readonly object Gate = new();
        private static readonly string ReportPath = Path.Combine(AppContext.BaseDirectory, "perf-results.csv");

        public static double MedianMs(string name, int items, Action action, int warmup = 2, int runs = 7)
        {
            for (var i = 0; i < warmup; i++) action();

            var samples = new double[runs];
            for (var i = 0; i < runs; i++)
            {
                var watch = Stopwatch.StartNew();
                action();
                samples[i] = watch.Elapsed.TotalMilliseconds;
            }

            Array.Sort(samples);
            var median = samples[runs / 2];
            Record(name, items, median);
            return median;
        }

        public static long AllocatedBytes(Action action)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            action();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        private static void Record(string name, int items, double medianMs)
        {
            var line = string.Create(CultureInfo.InvariantCulture,
                $"{name},{items},{medianMs:0.###},{Environment.ProcessorCount},{DateTime.UtcNow:O}");

            lock (Gate)
            {
                if (!File.Exists(ReportPath))
                    File.WriteAllText(ReportPath, "name,items,median_ms,cpu_count,utc" + Environment.NewLine);

                File.AppendAllText(ReportPath, line + Environment.NewLine);
            }
        }
    }
}
