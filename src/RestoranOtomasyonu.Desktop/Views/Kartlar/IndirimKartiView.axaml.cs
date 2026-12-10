using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace RestoranOtomasyonu.Desktop.Views.Kartlar;

public partial class IndirimKartiView : UserControl
{
    public IndirimKartiView()
    {
        InitializeComponent();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        DegerKutusu.Focus();
        ImleciSonaGetir();
    }

    /// <summary>Hazır seçenek metni değiştirince yazmaya sondan devam edilsin.</summary>
    private void HazirSecildi(object? gonderen, RoutedEventArgs e)
    {
        // Düğmenin komutu bu olaydan sonra çalışır; metin değiştikten sonrası beklenir.
        Dispatcher.UIThread.Post(ImleciSonaGetir);
    }

    private void ImleciSonaGetir()
    {
        DegerKutusu.CaretIndex = DegerKutusu.Text?.Length ?? 0;
    }
}
