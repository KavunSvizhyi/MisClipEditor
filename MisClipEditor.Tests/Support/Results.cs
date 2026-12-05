using System.Globalization;

namespace MisClipEditor.Tests.Support;

internal static class Results
{
    private static readonly object Gate = new();
    private static readonly string Session = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
    private static readonly string Folder =
        Environment.GetEnvironmentVariable("MISCLIP_RESULTS") ?? Path.Combine(AppContext.BaseDirectory, "results");

    public static string FilePath => Path.Combine(Folder, "measurements.csv");

    public static void Add(
        string suite, string metric, string param, object paramValue, int run, double value, string unit)
    {
        var line = string.Join(",",
            "MisClip", Session, Environment.MachineName, Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture),
            suite, metric, param, Convert.ToString(paramValue, CultureInfo.InvariantCulture),
            run.ToString(CultureInfo.InvariantCulture),
            value.ToString("0.####", CultureInfo.InvariantCulture), unit);

        lock (Gate)
        {
            Directory.CreateDirectory(Folder);

            if (!File.Exists(FilePath))
                File.WriteAllText(FilePath, "app,session,machine,cpu,suite,metric,param,param_value,run,value,unit" + Environment.NewLine);

            File.AppendAllText(FilePath, line + Environment.NewLine);
        }
    }
}
