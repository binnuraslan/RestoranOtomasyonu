using CommunityToolkit.Mvvm.ComponentModel;

namespace RestoranOtomasyonu.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Greeting { get; set; } = "Restoran Otomasyonu";
}
