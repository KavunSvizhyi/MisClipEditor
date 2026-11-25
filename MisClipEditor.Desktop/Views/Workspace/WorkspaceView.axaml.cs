using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.ViewModels.Workspace;
using MisClipEditor.Desktop.ViewModels.Workspace.Inspector;

namespace MisClipEditor.Desktop.Views.Workspace
{
    public partial class WorkspaceView : UserControl
    {
        private const int LeftPanelColumn = 1;
        private const int ContentColumn = 3;
        private const int RightPanelColumn = 5;
        private const int PlayerRow = 0;
        private const int TimelineRow = 2;

        private WorkspaceViewModel? _viewModel;

        private double _leftWidth;   
        private double _rightWidth;  
        private bool? _leftOpen;
        private bool? _rightOpen;

        public WorkspaceView()
        {
            InitializeComponent();
            ApplyMetrics();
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

        private void Subscribe()
        {
            Unsubscribe();

            _viewModel = DataContext as WorkspaceViewModel;
            if (_viewModel is null) return;

            _viewModel.Rail.PropertyChanged += OnRailChanged;
            _viewModel.Inspector.PropertyChanged += OnInspectorChanged;

            ApplyLeftPanel();
            ApplyRightPanel();
        }

        private void Unsubscribe()
        {
            if (_viewModel is not null)
            {
                _viewModel.Rail.PropertyChanged -= OnRailChanged;
                _viewModel.Inspector.PropertyChanged -= OnInspectorChanged;
            }

            _viewModel = null;
        }

        private void OnRailChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(NavigationRailViewModel.IsPanelOpen))
                ApplyLeftPanel();
        }

        private void OnInspectorChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(InspectorViewModel.IsPanelVisible))
                ApplyRightPanel();
        }

        private void ApplyMetrics()
        {
            var rows = MainGrid.RowDefinitions;
            rows[PlayerRow].MinHeight = ThemeResources.Metric("PlayerMinHeight", 240);
            rows[TimelineRow].MinHeight = ThemeResources.Metric("TimelineMinHeight", 180);
            rows[TimelineRow].Height = new GridLength(ThemeResources.Metric("TimelineDefaultHeight", 300));

            WorkspaceGrid.ColumnDefinitions[ContentColumn].MinWidth = ThemeResources.Metric("WorkspaceContentMinWidth", 200);
        }

        private void ApplyLeftPanel()
        {
            var open = _viewModel?.Rail.IsPanelOpen ?? true;
            if (_leftOpen == open) return;

            _leftOpen = open;
            ApplyPanel(LeftPanelColumn, open, ref _leftWidth, "SidePanelDefaultWidth", 320);
        }

        private void ApplyRightPanel()
        {
            var open = _viewModel?.Inspector.IsPanelVisible ?? false;
            if (_rightOpen == open) return;

            _rightOpen = open;
            ApplyPanel(RightPanelColumn, open, ref _rightWidth, "InspectorWidth", 280);
        }

        private void ApplyPanel(int columnIndex, bool open, ref double rememberedWidth, string defaultKey, double fallback)
        {
            var column = WorkspaceGrid.ColumnDefinitions[columnIndex];

            if (open)
            {
                column.MinWidth = ThemeResources.Metric("SidePanelMinWidth", 220);
                column.MaxWidth = ThemeResources.Metric("SidePanelMaxWidth", 560);
                column.Width = new GridLength(rememberedWidth > 0 ? rememberedWidth : ThemeResources.Metric(defaultKey, fallback));
                return;
            }

            if (column.Width.IsAbsolute && column.Width.Value > 0)
                rememberedWidth = column.Width.Value;

            column.MinWidth = 0;
            column.Width = new GridLength(0);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Handled || DataContext is not WorkspaceViewModel workspace) return;
            if (e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Control or KeyModifiers.Shift)) return;

            if (OwnsKey(e.Source, e.Key)) return;

            IRelayCommand? command;
            switch (e.KeyModifiers)
            {
                case KeyModifiers.Control: command = CtrlCommand(workspace, e.Key); break;
                case KeyModifiers.Shift: command = ShiftCommand(workspace, e.Key); break;
                default: command = PlainCommand(workspace, e.Key); break;
            }

            if (command is null || !command.CanExecute(null)) return;

            command.Execute(null);
            e.Handled = true;
        }

        private static IRelayCommand? CtrlCommand(WorkspaceViewModel workspace, Key key)
        {
            switch (key)
            {
                case Key.C: return workspace.Timeline.CopyCommand;
                case Key.X: return workspace.Timeline.CutCommand;
                case Key.V: return workspace.Timeline.PasteCommand;
                case Key.A: return workspace.Timeline.SelectAllCommand;
                case Key.E: return workspace.Timeline.ExtractAudioCommand;
                default: return null;
            }
        }

        private static IRelayCommand? ShiftCommand(WorkspaceViewModel workspace, Key key)
        {
            switch (key)
            {
                case Key.H: return workspace.Timeline.FlipHorizontalCommand;
                case Key.V: return workspace.Timeline.FlipVerticalCommand;
                default: return null;
            }
        }

        private static IRelayCommand? PlainCommand(WorkspaceViewModel workspace, Key key)
        {
            switch (key)
            {
                case Key.Space: return workspace.Player.TogglePlayCommand;
                case Key.Left: return workspace.Player.StepBackCommand;
                case Key.Right: return workspace.Player.StepForwardCommand;
                case Key.Home: return workspace.Player.GoToStartCommand;
                case Key.End: return workspace.Player.GoToEndCommand;
                case Key.K: return workspace.Player.Transform.ToggleKeyframeCommand;
                case Key.Escape: return workspace.Timeline.ClearSelectionCommand;
                default: return null;
            }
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
    }
}