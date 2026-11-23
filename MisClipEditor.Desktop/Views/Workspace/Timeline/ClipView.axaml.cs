using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.Views.Workspace.Timeline
{
    public partial class ClipView : UserControl
    {
        public ClipView() => InitializeComponent();

        public int KeyframeIndexAt(PointerEventArgs e) =>
            KeyframeStripControl.IsVisible ? KeyframeStripControl.IndexAt(e.GetPosition(KeyframeStripControl)) : -1;
    }
}