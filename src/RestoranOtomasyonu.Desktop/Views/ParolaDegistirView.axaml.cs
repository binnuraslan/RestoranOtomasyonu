using Avalonia.Controls;
using Avalonia.Interactivity;

namespace RestoranOtomasyonu.Desktop.Views;

public partial class ParolaDegistirView : UserControl
{
    public ParolaDegistirView()
    {
        InitializeComponent();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        MevcutParolaKutusu.Focus();
    }
}
