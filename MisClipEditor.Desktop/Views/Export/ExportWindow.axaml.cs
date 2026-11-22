using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using MisClipEditor.Desktop.ViewModels.Export;

namespace MisClipEditor.Desktop.Views.Export
{
    public partial class ExportWindow : Window
    {
        private ExportViewModel? _viewModel;
        private bool _closeWhenFinished;

        public ExportWindow()
        {
            InitializeComponent();

            KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape && _viewModel is { IsRendering: false })
                    Close();
            };
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (_viewModel is not null) _viewModel.Finished -= OnFinished;
            _viewModel = DataContext as ExportViewModel;
            if (_viewModel is not null) _viewModel.Finished += OnFinished;
        }

        private void OnFinished()
        {
            if (_closeWhenFinished) Close();
        }

        protected override void OnClosing(WindowClosingEventArgs e)
        {
            base.OnClosing(e);

            if (_viewModel is not { IsRendering: true }) return;

            e.Cancel = true;
            _closeWhenFinished = true;
            _viewModel.CancelCommand.Execute(null);
        }

        private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
    }
}