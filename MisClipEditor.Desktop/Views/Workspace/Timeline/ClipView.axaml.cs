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

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            if (DataContext is ClipViewModel clip &&
                e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                clip.SelectCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}