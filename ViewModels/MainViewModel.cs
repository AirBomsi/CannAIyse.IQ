using CommunityToolkit.Mvvm.ComponentModel;

namespace CannAIyse.IQ.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome to Avalonia!";
}
