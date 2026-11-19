using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public sealed record RecentProject(string Path, string Name, DateTimeOffset LastOpened);
}
