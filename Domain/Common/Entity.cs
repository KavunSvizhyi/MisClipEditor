using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Common
{
    public abstract class Entity
    {
        public Guid Id { get; } = Guid.NewGuid();
    }
}
