using MisClipEditor.Desktop.Services.Contracts;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MisClipEditor.Desktop.Services
{
    public sealed class JsonSettingsService : ISettingsService
    {
        private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly string _filePath;

        public JsonSettingsService(string? filePath = null)
        {
            _filePath = filePath ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                AppInfo.Name,
                "settings.json");

            Current = Load();
        }

        public AppSettings Current { get; private set; }

        public event Action? Changed;

        public void Update(Func<AppSettings, AppSettings> change)
        {
            var updated = change(Current);
            if (updated == Current) return;

            Current = updated;
            Persist();
            Changed?.Invoke();
        }

        private AppSettings Load()
        {
            try
            {
                if (!File.Exists(_filePath)) return new AppSettings();

                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_filePath), Options)
                       ?? new AppSettings();
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Не вдалося прочитати налаштування: {e.Message}");
                return new AppSettings();
            }
        }

        private void Persist()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

                var tempPath = _filePath + ".tmp";
                File.WriteAllText(tempPath, JsonSerializer.Serialize(Current, Options));
                File.Move(tempPath, _filePath, overwrite: true);
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Не вдалося зберегти налаштування: {e.Message}");
            }
        }
    }
}
