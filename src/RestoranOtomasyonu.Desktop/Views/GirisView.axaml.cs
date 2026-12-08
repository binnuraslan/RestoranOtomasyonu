using Avalonia.Controls;
using Avalonia.Interactivity;

namespace RestoranOtomasyonu.Desktop.Views;

public partial class GirisView : UserControl
{
    public GirisView()
    {
        InitializeComponent();
    }

    /// <summary>Ekran açılınca doğrudan kullanıcı adı yazılabilsin.</summary>
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        KullaniciAdiKutusu.Focus();
    }
}
