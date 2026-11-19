using MisClipEditor.Desktop.Services.Contracts;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public sealed class ShellService : IShellService
    {
        public void RevealInFolder(string filePath)
        {
            try
            {
                if (OperatingSystem.IsWindows())
                    Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{filePath}\"")
                    {
                        UseShellExecute = true
                    });
                else if (OperatingSystem.IsMacOS())
                    Process.Start("open", ["-R", filePath]);
                else
                    Process.Start("xdg-open", Path.GetDirectoryName(filePath) ?? "/");
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Не вдалося показати файл у папці: {e.Message}");
            }
        }
    }
}
