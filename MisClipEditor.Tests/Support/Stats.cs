namespace MisClipEditor.Tests.Support;

internal static class Stats
{
    public static double Median(IReadOnlyList<double> values)
    {
        var sorted = values.Order().ToList();
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }

    public static double Percentile(IReadOnlyList<double> values, double percent)
    {
        var sorted = values.Order().ToList();
        var index = (int)Math.Ceiling(percent / 100 * sorted.Count) - 1;
        return sorted[Math.Clamp(index, 0, sorted.Count - 1)];
    }

    public static double LogLogSlope(IReadOnlyList<(double X, double Y)> points)
    {
        var xs = points.Select(p => Math.Log(p.X)).ToList();
        var ys = points.Select(p => Math.Log(Math.Max(p.Y, 1e-3))).ToList();
        var mx = xs.Average();
        var my = ys.Average();

        var numerator = xs.Zip(ys).Sum(t => (t.First - mx) * (t.Second - my));
        var denominator = xs.Sum(x => (x - mx) * (x - mx));
        return numerator / denominator;
    }
}