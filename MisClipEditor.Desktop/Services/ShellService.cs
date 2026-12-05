using MisClipEditor.Desktop.Services.Contracts;
using System.Diagnostics;

namespace MisClipEditor.Desktop.Services
{
    public sealed class ShellService : IShellService
    {
        public void RevealInFolder(string filePath)
        {
            try
            {
                var fullPath = Path.GetFullPath(filePath);

                if (OperatingSystem.IsWindows())
                {
                    var startInfo = new ProcessStartInfo(
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"))
                    {
                        UseShellExecute = true
                    };
                    startInfo.ArgumentList.Add($"/select,{fullPath}");
                    Process.Start(startInfo);
                }
                else if (OperatingSystem.IsMacOS())
                    Process.Start("/usr/bin/open", ["-R", fullPath]);
                else
                    Process.Start("/usr/bin/xdg-open", Path.GetDirectoryName(fullPath) ?? "/");
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Could not show file in folder: {e.Message}");
            }
        }
    }
}
