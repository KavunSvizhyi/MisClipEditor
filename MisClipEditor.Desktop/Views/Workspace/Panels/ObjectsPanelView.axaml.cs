using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MisClipEditor.Desktop.ViewModels.Workspace.Panels;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.Views.Workspace.Panels
{
    public partial class ObjectsPanelView : UserControl
    {
        private readonly CardDragger<ObjectCardViewModel> _dragger;

        public ObjectsPanelView()
        {
            InitializeComponent();

            _dragger = new CardDragger<ObjectCardViewModel>(
                this, CardList, card => card.AddCommand.CanExecute(null), card => new ObjectDragItem(card));
        }
    }
}