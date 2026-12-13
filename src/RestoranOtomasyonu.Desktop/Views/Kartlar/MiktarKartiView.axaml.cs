using Avalonia.Controls;
using Avalonia.Interactivity;

namespace RestoranOtomasyonu.Desktop.Views.Kartlar;

public partial class MiktarKartiView : UserControl
{
    public MiktarKartiView()
    {
        InitializeComponent();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        MiktarKutusu.Focus();
    }
}
