using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IRecentProjectsService
    {
        IReadOnlyList<RecentProject> Items { get; }

        event Action? Changed;

        void Add(string path, string name);

        void Remove(string path);
    }
}
