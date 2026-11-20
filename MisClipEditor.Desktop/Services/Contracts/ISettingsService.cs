using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface ISettingsService
    {
        AppSettings Current { get; }

        event Action? Changed;

        void Update(Func<AppSettings, AppSettings> change);
    }
}
