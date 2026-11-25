using Avalonia.Threading;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Projects;
using MisClipEditor.Desktop.Services.Contracts;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace MisClipEditor.Desktop.Services
{
    public sealed class AutosaveService : IAutosaveService, IDisposable
    {
        private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

        private readonly ProjectSession _session;
        private readonly IProjectSnapshotter _snapshotter;
        private readonly ISettingsService _settings;
        private readonly string _folder;
        private readonly string _metaPath;

        private DispatcherTimer? _timer;
        private Task _tail = Task.CompletedTask;   
        private Guid? _trackedProjectId;          
        private bool _started;

        public AutosaveService(ProjectSession session, IProjectSnapshotter snapshotter, ISettingsService settings)
        {
            _session = session;
            _snapshotter = snapshotter;
            _settings = settings;

            _folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppInfo.Name, "autosave");
            ProjectFilePath = Path.Combine(_folder, "autosave.vep");
            _metaPath = Path.Combine(_folder, "autosave.json");

            Info = ReadInfo();
        }

        public AutosaveInfo? Info { get; private set; }

        public string ProjectFilePath { get; }

        public event Action? Changed;

        public void Start()
        {
            if (_started) return;
            _started = true;

            var timer = new DispatcherTimer { Interval = IntervalOf(_settings.Current) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                Save();
            };
            _timer = timer;

            _session.Edited += _ => OnEdited();
            _session.Changed += OnSessionChanged;
            _session.Saved += OnSaved;
            _settings.Changed += OnSettingsChanged;
        }

        public void Clear()
        {
            _timer?.Stop();
            Enqueue(DeleteAsync);

            if (Info is null) return;

            Info = null;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            _timer?.Stop();

            try { _tail.Wait(TimeSpan.FromSeconds(2)); } catch { }
        }

        private static TimeSpan IntervalOf(AppSettings settings) =>
            TimeSpan.FromSeconds(Math.Clamp(settings.AutosaveIntervalSeconds, 5, 3600));

        private void OnSettingsChanged()
        {
            if (_timer is not { } timer) return;

            var interval = IntervalOf(_settings.Current);
            if (timer.Interval != interval)
            {
                var wasRunning = timer.IsEnabled;
                timer.Stop();
                timer.Interval = interval;
                if (wasRunning) timer.Start();
            }

            if (!_settings.Current.AutosaveEnabled)
            {
                timer.Stop();
                return;
            }

            if (_trackedProjectId is not null && _session.IsDirty && !timer.IsEnabled)
                timer.Start();
        }

        private void OnEdited()
        {
            _trackedProjectId = _session.Current?.Id;

            if (_settings.Current.AutosaveEnabled && _timer is { IsEnabled: false })
                _timer.Start();
        }

        private void OnSessionChanged()
        {
            if (_session.Current is null)
            {
                StopTracking();
                return;
            }

            if (_trackedProjectId == _session.Current.Id && !_session.IsDirty)
            {
                StopTracking();
                Clear();
            }
        }

        private void OnSaved()
        {
            StopTracking();

            if (Info is { } info && info.ProjectId == _session.Current?.Id)
                Clear();
        }

        private void StopTracking()
        {
            _timer?.Stop();
            _trackedProjectId = null;
        }

        private void Save()
        {
            if (!_settings.Current.AutosaveEnabled) return;
            if (_session.Current is not { } project || project.Id != _trackedProjectId) return;

            if (!_session.IsDirty)
            {
                StopTracking();
                Clear();
                return;
            }

            string data;
            try
            {
                data = _snapshotter.Capture(project).Data;
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Autosave snapshot failed: {e.Message}");
                return;
            }

            var info = new AutosaveInfo(project.Id, project.Name, _session.FilePath, DateTimeOffset.Now);
            Enqueue(() => WriteAsync(data, info));

            Info = info;
            Changed?.Invoke();
        }

        private void Enqueue(Func<Task> work) =>
            _tail = _tail.ContinueWith(_ => work(), TaskScheduler.Default).Unwrap();

        private async Task WriteAsync(string data, AutosaveInfo info)
        {
            try
            {
                Directory.CreateDirectory(_folder);

                var tempProject = ProjectFilePath + ".tmp";
                var tempMeta = _metaPath + ".tmp";

                await File.WriteAllTextAsync(tempProject, data);
                await File.WriteAllTextAsync(tempMeta, JsonSerializer.Serialize(info, Options));

                File.Move(tempProject, ProjectFilePath, overwrite: true);
                File.Move(tempMeta, _metaPath, overwrite: true);
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Autosave failed: {e.Message}");
            }
        }

        private Task DeleteAsync()
        {
            foreach (var path in new[] { ProjectFilePath, _metaPath, ProjectFilePath + ".tmp", _metaPath + ".tmp" })
            {
                try { File.Delete(path); } catch { }
            }

            return Task.CompletedTask;
        }

        private AutosaveInfo? ReadInfo()
        {
            try
            {
                if (!File.Exists(_metaPath) || !File.Exists(ProjectFilePath)) return null;

                return JsonSerializer.Deserialize<AutosaveInfo>(File.ReadAllText(_metaPath), Options);
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Could not read the autosave info: {e.Message}");
                return null;
            }
        }
    }
}
