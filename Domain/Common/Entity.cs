using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Common
{
    public abstract class Entity
    {
        protected Entity() : this(Guid.NewGuid()) { }
        protected Entity(Guid id) => Id = id;

        public Guid Id { get; }
    }
}
