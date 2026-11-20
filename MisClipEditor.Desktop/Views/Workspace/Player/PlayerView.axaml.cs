using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using MisClipEditor.Desktop.ViewModels.Workspace.Player;

namespace MisClipEditor.Desktop.Views.Workspace.Player
{
    public partial class PlayerView : UserControl
    {
        public PlayerView()
        {
            InitializeComponent();

            TransformBox.TransformRequested += (x, y, scale) =>
            {
                if (DataContext is PlayerViewModel player)
                    player.Transform.Apply(x, y, scale);
            };
        }
    }
}