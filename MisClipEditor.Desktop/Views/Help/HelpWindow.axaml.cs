using Avalonia.Controls;
using Avalonia.Input;

namespace MisClipEditor.Desktop.Views.Help
{
    public partial class HelpWindow : Window
    {
        public HelpWindow()
        {
            InitializeComponent();

            KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape) Close();
            };
        }
    }
}