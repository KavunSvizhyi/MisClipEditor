using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Projects
{
    public sealed record ProjectEdit(string? CoalesceKey, string? Description);

    public sealed class ProjectSession
    {
        public VideoProject? Current { get; private set; }
        public string? FilePath { get; private set; }
        public bool IsDirty { get; private set; }

        public event Action? Changed;
        public event Action<ProjectEdit>? Edited;
        public event Action? Saved;

        public void Open(VideoProject project, string? filePath = null, bool isDirty = false)
        {
            Current = project;
            FilePath = filePath;
            IsDirty = isDirty;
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

        public void NotifyChanged(string? coalesceKey = null, string? description = null)
        {
            IsDirty = true;
            Edited?.Invoke(new ProjectEdit(coalesceKey, description));  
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
