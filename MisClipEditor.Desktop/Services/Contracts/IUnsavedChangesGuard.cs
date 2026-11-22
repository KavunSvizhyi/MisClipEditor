using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public interface IUnsavedChangesGuard
    {
        Task<bool> ConfirmAsync();
    }
}
