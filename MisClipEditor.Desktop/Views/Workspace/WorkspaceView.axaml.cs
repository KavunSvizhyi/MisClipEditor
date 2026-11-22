using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using MisClipEditor.Desktop.ViewModels.Workspace;
using AvaloniaApplication = Avalonia.Application;

namespace MisClipEditor.Desktop.Views.Workspace
{
    public partial class WorkspaceView : UserControl
    {
        private const int SidePanelColumn = 1;
        private const int PlayerRow = 0;
        private const int TimelineRow = 2;

        private WorkspaceViewModel? _viewModel;
        private double _openWidth;

        public WorkspaceView()
        {
            InitializeComponent();
            ApplyRowMetrics();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            Subscribe();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            Unsubscribe();
            base.OnDetachedFromVisualTree(e);
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (this.IsAttachedToVisualTree()) Subscribe();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Handled || e.KeyModifiers != KeyModifiers.None || DataContext is not WorkspaceViewModel workspace)
                return;

            if (OwnsKey(e.Source, e.Key)) return;

            IRelayCommand? command = e.Key switch
            {
                Key.Space => workspace.Player.TogglePlayCommand,
                Key.Left => workspace.Player.StepBackCommand,
                Key.Right => workspace.Player.StepForwardCommand,
                Key.Home => workspace.Player.GoToStartCommand,
                Key.End => workspace.Player.GoToEndCommand,
                Key.K => workspace.Player.Transform.ToggleKeyframeCommand,
                _ => null
            };

            if (command is null || !command.CanExecute(null)) return;

            command.Execute(null);
            e.Handled = true;
        }

        private static bool OwnsKey(object? source, Key key)
        {
            if (source is not Visual visual) return false;

            if (visual.FindAncestorOfType<TextBox>(includeSelf: true) is not null) return true;
            if (visual.FindAncestorOfType<ComboBox>(includeSelf: true) is not null) return true;
            if (visual.FindAncestorOfType<Slider>(includeSelf: true) is not null) return true;

            return key == Key.Space
                   && (visual.FindAncestorOfType<Button>(includeSelf: true) is not null
                       || visual.FindAncestorOfType<ToggleButton>(includeSelf: true) is not null);
        }

        private void Subscribe()
        {
            Unsubscribe();

            _viewModel = DataContext as WorkspaceViewModel;
            if (_viewModel is null) return;

            _viewModel.Rail.PropertyChanged += OnRailPropertyChanged;
            ApplyPanelState();
        }

        private void Unsubscribe()
        {
            if (_viewModel is not null)
                _viewModel.Rail.PropertyChanged -= OnRailPropertyChanged;

            _viewModel = null;
        }

        private void OnRailPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(NavigationRailViewModel.IsPanelOpen))
                ApplyPanelState();
        }

        private void ApplyRowMetrics()
        {
            var rows = MainGrid.RowDefinitions;
            rows[PlayerRow].MinHeight = Metric("PlayerMinHeight", 240);
            rows[TimelineRow].MinHeight = Metric("TimelineMinHeight", 180);
            rows[TimelineRow].Height = new GridLength(Metric("TimelineDefaultHeight", 300));
        }

        private void ApplyPanelState()
        {
            var column = WorkspaceGrid.ColumnDefinitions[SidePanelColumn];
            var isOpen = _viewModel?.Rail.IsPanelOpen ?? true;

            if (isOpen)
            {
                column.MinWidth = Metric("SidePanelMinWidth", 220);
                column.MaxWidth = Metric("SidePanelMaxWidth", 560);
                column.Width = new GridLength(_openWidth > 0 ? _openWidth : Metric("SidePanelDefaultWidth", 320));
            }
            else
            {
                if (column.Width.IsAbsolute && column.Width.Value > 0)
                    _openWidth = column.Width.Value;

                column.MinWidth = 0;
                column.Width = new GridLength(0);
            }
        }

        private static double Metric(string key, double fallback) =>
            AvaloniaApplication.Current is { } app &&
            app.TryGetResource(key, null, out var value) &&
            value is double number
                ? number
                : fallback;
    }
}