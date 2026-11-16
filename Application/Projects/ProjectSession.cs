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

        public VideoProject Require() =>
            Current ?? throw new InvalidOperationException("A project is not opened.");

        public void NotifyChanged()
        {
            IsDirty = true;
            Changed?.Invoke();
        }

        public void MarkSaved(string filePath)
        {
            FilePath = filePath;
            IsDirty = false;
            Changed?.Invoke();
        }
    }
}
