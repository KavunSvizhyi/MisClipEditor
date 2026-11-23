using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Projects
{
    public sealed class ClipClipboard
    {
        public Guid? ProjectId { get; private set; }
        public IReadOnlyList<ClipTemplate> Items { get; private set; } = [];

        public event Action? Changed;

        public bool HasItemsFor(Guid projectId) => ProjectId == projectId && Items.Count > 0;

        public void Set(Guid projectId, IReadOnlyList<ClipTemplate> items)
        {
            ProjectId = projectId;
            Items = items;
            Changed?.Invoke();
        }
    }
}
