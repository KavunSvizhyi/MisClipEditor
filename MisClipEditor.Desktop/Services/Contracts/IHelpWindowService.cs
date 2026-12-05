using MisClipEditor.Desktop.ViewModels.Help;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IHelpWindowService
    {
        void Show(HelpPage page = HelpPage.Guide);
    }
}
