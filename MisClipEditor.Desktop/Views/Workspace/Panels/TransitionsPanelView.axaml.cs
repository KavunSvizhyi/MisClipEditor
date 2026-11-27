using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using MisClipEditor.Desktop.ViewModels.Workspace.Panels;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.Views.Workspace.Panels
{
    public partial class TransitionsPanelView : UserControl
    {
        private readonly CardDragger<TransitionCardViewModel> _dragger;

        public TransitionsPanelView()
        {
            InitializeComponent();

            _dragger = new CardDragger<TransitionCardViewModel>(
                this, CardList, card => card.AddCommand.CanExecute(null), card => new TransitionDragItem(card));
        }
    }
}