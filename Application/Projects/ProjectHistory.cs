using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Application.Projects
{
    public sealed class ProjectHistory
    {
        private const int MaxEntries = 100;
        private const long CoalesceWindowMs = 1000;

        private VideoProject? _project;
        private Entry? _current;
        private long _version;
        private long _savedVersion = -1;
        private string? _lastKey;
        private long _lastEditTick;
        private bool _restoring;

        private sealed record Entry(ProjectSnapshot Snapshot, long Version);

        private sealed record Step(Entry Target, string? Description);

        private readonly ProjectSession _session;
        private readonly IProjectSnapshotter _snapshotter;
        private readonly List<Step> _undo = [];
        private readonly List<Step> _redo = [];

        public ProjectHistory(ProjectSession session, IProjectSnapshotter snapshotter)
        {
            _session = session;
            _snapshotter = snapshotter;

            _session.Changed += OnSessionChanged;
            _session.Edited += OnEdited;
            _session.Saved += OnSaved;

            Reset();
        }

        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;

        public string? UndoDescription => _undo.Count > 0 ? _undo[^1].Description : null;
        public string? RedoDescription => _redo.Count > 0 ? _redo[^1].Description : null;

        public event Action? Changed;

        public void Undo()
        {
            if (_undo.Count == 0 || _current is null) 
                return;

            var step = _undo[^1];
            var previous = _current;
            Apply(step.Target);  

            _undo.RemoveAt(_undo.Count - 1);
            _redo.Add(new Step(previous, step.Description));
            Changed?.Invoke();
        }

        public void Redo()
        {
            if (_redo.Count == 0 || _current is null) 
                return;

            var step = _redo[^1];
            var previous = _current;
            Apply(step.Target);

            _redo.RemoveAt(_redo.Count - 1);
            _undo.Add(new Step(previous, step.Description));
            Changed?.Invoke();
        }


        private void OnSessionChanged()
        {
            if (_restoring) return;

            if (!ReferenceEquals(_session.Current, _project))
                Reset();
        }

        private void OnEdited(ProjectEdit edit)
        {
            if (_restoring || _current is null) 
                return;

            if (!ReferenceEquals(_session.Current, _project))
            {
                Reset();
                return;
            }

            var now = Environment.TickCount64;
            var merge = edit.CoalesceKey is not null
                        && edit.CoalesceKey == _lastKey
                        && now - _lastEditTick <= CoalesceWindowMs
                        && _undo.Count > 0;

            if (!merge)
            {
                _undo.Add(new Step(_current, edit.Description));
                if (_undo.Count > MaxEntries)
                    _undo.RemoveAt(0);

                _redo.Clear();
            }

            _current = new Entry(_snapshotter.Capture(_project!), ++_version);
            _lastKey = edit.CoalesceKey;
            _lastEditTick = now;

            Changed?.Invoke();
        }

        private void OnSaved()
        {
            if (_current is null) 
                return;

            _savedVersion = _current.Version;
            _lastKey = null;
        }

        private void Apply(Entry entry)
        {
            var project = _snapshotter.Restore(entry.Snapshot);

            _restoring = true;
            try
            {
                _project = project;
                _current = entry;
                _lastKey = null;

                _session.Replace(project, isDirty: entry.Version != _savedVersion);
            }
            finally
            {
                _restoring = false;
            }
        }

        private void Reset()
        {
            _undo.Clear();
            _redo.Clear();
            _lastKey = null;
            _project = _session.Current;

            if (_project is null)
            {
                _current = null;
                _savedVersion = -1;
            }
            else
            {
                _current = new Entry(_snapshotter.Capture(_project), ++_version);
                _savedVersion = _session.IsDirty ? -1 : _current.Version;
            }

            Changed?.Invoke();
        }
    }
}
