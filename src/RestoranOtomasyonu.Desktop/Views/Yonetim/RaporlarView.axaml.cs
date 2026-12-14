using Avalonia.Controls;
using RestoranOtomasyonu.Business.Raporlar;

namespace RestoranOtomasyonu.Desktop.Views.Yonetim;

public partial class RaporlarView : UserControl
{
    public RaporlarView()
    {
        InitializeComponent();

        // Kritik seviyenin altındaki malzemeler bordo yazılır.
        StokTablosu.LoadingRow += (_, e) => e.Row.Classes.Set("kritik", e.Row.DataContext is StokRaporSatiri { KritikMi: true });
    }
}
