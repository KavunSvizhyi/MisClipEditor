using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Common
{
    public sealed class DomainException(string message) : Exception(message);
}
