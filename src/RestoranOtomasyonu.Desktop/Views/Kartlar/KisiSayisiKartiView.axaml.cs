using Avalonia.Controls;
using Avalonia.Interactivity;

namespace RestoranOtomasyonu.Desktop.Views.Kartlar;

public partial class KisiSayisiKartiView : UserControl
{
    public KisiSayisiKartiView()
    {
        InitializeComponent();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        OnayDugmesi.Focus();
    }
}
