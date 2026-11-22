using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;
using MisClipEditor.Desktop.ViewModels.Workspace.Player;

namespace MisClipEditor.Desktop.Views.Workspace.Player
{
    public partial class PlayerView : UserControl
    {
        public PlayerView()
        {
            InitializeComponent();

            TransformBox.TransformRequested += (x, y, scale, rotation, left, top, right, bottom) =>
            {
                if (DataContext is PlayerViewModel player)
                    player.Transform.Apply(x, y, scale, rotation, left, top, right, bottom);
            };

            TransformBox.PickRequested += (fx, fy) =>
            {
                if (DataContext is PlayerViewModel player)
                    player.Transform.PickAt(fx, fy);
            };

            TransformBox.InteractionStarted += () =>
            {
                if (DataContext is PlayerViewModel player)
                    _ = player.BeginLiveAsync();
            };

            TransformBox.InteractionEnded += () =>
            {
                if (DataContext is PlayerViewModel player)
                    player.EndLive();
            };

            TransformBox.CoverTest = (fx, fy) =>
                DataContext is PlayerViewModel player && player.Transform.IsCoveredByOtherObject(fx, fy);

            TransformBox.AddHandler(
                PointerPressedEvent,
                (_, _) => this.FindAncestorOfType<WorkspaceView>()?.Focus(),
                RoutingStrategies.Tunnel);
        }
    }
}