using MisClipEditor.Desktop.ViewModels.Help;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IHelpWindowService
    {
        void Show(HelpPage page = HelpPage.Guide);
    }
}
