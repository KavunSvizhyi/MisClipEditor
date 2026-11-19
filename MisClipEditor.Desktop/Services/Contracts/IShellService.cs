using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IShellService
    {
        void RevealInFolder(string filePath);
    }
}
