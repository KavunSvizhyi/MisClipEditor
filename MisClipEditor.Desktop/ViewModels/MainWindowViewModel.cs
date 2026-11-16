using CommunityToolkit.Mvvm.ComponentModel;

namespace MisClipEditor.Desktop.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome to Avalonia!";
}
