using Avalonia.Controls;

namespace RestoranOtomasyonu.Desktop.Views.Yonetim;

public partial class MalzemelerView : UserControl
{
    public MalzemelerView()
    {
        InitializeComponent();

        // Kritik seviyenin altındaki satırlar bordo yazılır. Satırlar yeniden kullanıldığı için her yüklemede ayarlanır.
        Tablo.LoadingRow += (_, e) =>
            e.Row.Classes.Set("kritik", e.Row.DataContext is RestoranOtomasyonu.Business.Stok.MalzemeModeli { KritikSeviyedeMi: true });
    }
}
