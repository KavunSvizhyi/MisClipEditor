using System.Diagnostics;

namespace MisClipEditor.Tests.Support;

internal static class Sweep
{
    // prepare будує дані для розміру n (час підготовки не міряється) і повертає дію, яку міряємо
    public static double Run(
        string suite, string metric, int[] sizes, Func<int, Action> prepare, int runs = 5)
    {
        var points = new List<(double, double)>();

        foreach (var n in sizes)
        {
            var action = prepare(n);
            action();   // прогрів JIT і кешів

            var samples = new List<double>();
            for (var run = 0; run < runs; run++)
            {
                var watch = Stopwatch.StartNew();
                action();
                watch.Stop();

                samples.Add(watch.Elapsed.TotalMilliseconds);
                Results.Add(suite, metric, "clips", n, run, samples[^1], "ms");
            }

            points.Add((n, Stats.Median(samples)));
        }

        var slope = Stats.LogLogSlope(points);
        Results.Add(suite, metric + ".slope", "all", "all", 0, slope, "exponent");
        return slope;
    }
}