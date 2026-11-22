using Avalonia.Controls;
using Avalonia.Input;

namespace MisClipEditor.Desktop.Views.Dialogs
{
    public partial class MessageDialog : Window
    {
        public MessageDialog() => InitializeComponent();

        public MessageDialog(string title, string message, IReadOnlyList<DialogButton> buttons) : this()
        {
            Title = title;
            TitleText.Text = title;
            MessageText.Text = message;

            for (var i = 0; i < buttons.Count; i++)
            {
                var index = i;
                var button = new Button { Content = buttons[i].Text };
                if (buttons[i].IsPrimary) button.Classes.Add("primary");

                button.Click += (_, _) => Close(index);
                ButtonsPanel.Children.Add(button);
            }

            KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape) Close();
            };
        }
    }
}