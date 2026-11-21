using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Projects
{
    public sealed class ProjectSession
    {
        public VideoProject? Current { get; private set; }
        public string? FilePath { get; private set; }
        public bool IsDirty { get; private set; }

        public event Action? Changed;

        public event Action<string?>? Edited;

        public event Action? Saved;

        public void Open(VideoProject project, string? filePath = null)
        {
            Current = project;
            FilePath = filePath;
            IsDirty = false;
            Changed?.Invoke();
        }

        public void Close()
        {
            Current = null;
            FilePath = null;
            IsDirty = false;
            Changed?.Invoke();
        }

        public void Replace(VideoProject project, bool isDirty)
        {
            Current = project;
            IsDirty = isDirty;
            Changed?.Invoke();
        }

        public VideoProject Require() =>
            Current ?? throw new InvalidOperationException("No project is open.");

        public void NotifyChanged(string? coalesceKey = null)
        {
            IsDirty = true;
            Edited?.Invoke(coalesceKey); 
            Changed?.Invoke();
        }

        public void MarkSaved(string filePath)
        {
            FilePath = filePath;
            IsDirty = false;
            Saved?.Invoke();
            Changed?.Invoke();
        }
    }
}
