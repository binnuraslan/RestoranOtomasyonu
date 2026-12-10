using Avalonia.Controls;
using Avalonia.Interactivity;

namespace RestoranOtomasyonu.Desktop.Views.Kartlar;

public partial class YoneticiOnayiView : UserControl
{
    public YoneticiOnayiView()
    {
        InitializeComponent();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        KullaniciAdiKutusu.Focus();
    }
}
