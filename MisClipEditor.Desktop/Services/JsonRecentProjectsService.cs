using MisClipEditor.Desktop.Services.Contracts;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace MisClipEditor.Desktop.Services
{
    public sealed class JsonRecentProjectsService : IRecentProjectsService
    {
        private const int MaxItems = 10;

        private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };

        private static readonly StringComparison PathComparison =
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        private readonly string _filePath;
        private List<RecentProject> _items;

        public JsonRecentProjectsService(string? filePath = null)
        {
            _filePath = filePath ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                AppInfo.Name,
                "recent-projects.json");

            _items = Load();
        }

        public IReadOnlyList<RecentProject> Items => _items;

        public event Action? Changed;

        public void Add(string path, string name)
        {
            var fullPath = Path.GetFullPath(path);

            _items =
            [
                new RecentProject(fullPath, name, DateTimeOffset.Now),
            .. _items.Where(i => !string.Equals(i.Path, fullPath, PathComparison))
            ];

            if (_items.Count > MaxItems)
                _items = _items.Take(MaxItems).ToList();

            Persist();
            Changed?.Invoke();
        }

        public void Remove(string path)
        {
            var fullPath = Path.GetFullPath(path);
            var remaining = _items.Where(i => !string.Equals(i.Path, fullPath, PathComparison)).ToList();
            if (remaining.Count == _items.Count) return;

            _items = remaining;
            Persist();
            Changed?.Invoke();
        }

        private List<RecentProject> Load()
        {
            try
            {
                if (!File.Exists(_filePath)) return [];

                var items = JsonSerializer.Deserialize<List<RecentProject>>(File.ReadAllText(_filePath), Options);
                return items?
                    .Where(i => !string.IsNullOrWhiteSpace(i.Path))
                    .Take(MaxItems)
                    .ToList() ?? [];
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Не вдалося прочитати список недавніх проєктів: {e.Message}");
                return [];
            }
        }

        private void Persist()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

                var tempPath = _filePath + ".tmp";
                File.WriteAllText(tempPath, JsonSerializer.Serialize(_items, Options));
                File.Move(tempPath, _filePath, overwrite: true);
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Не вдалося зберегти список недавніх проєктів: {e.Message}");
            }
        }
    }
}
