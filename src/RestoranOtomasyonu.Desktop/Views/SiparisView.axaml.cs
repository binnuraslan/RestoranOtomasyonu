using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Threading;
using RestoranOtomasyonu.Desktop.ViewModels;

namespace RestoranOtomasyonu.Desktop.Views;

public partial class SiparisView : UserControl
{
    private SiparisViewModel? _izlenen;

    public SiparisView()
    {
        InitializeComponent();
    }

    /// <summary>Adisyona ürün eklenince yeni satır görünsün diye liste sona kaydırılır.</summary>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_izlenen is not null)
        {
            _izlenen.Kalemler.CollectionChanged -= KalemlerDegisti;
        }

        _izlenen = DataContext as SiparisViewModel;
        if (_izlenen is not null)
        {
            _izlenen.Kalemler.CollectionChanged += KalemlerDegisti;
        }
    }

    private void KalemlerDegisti(object? gonderen, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
        {
            Dispatcher.UIThread.Post(KalemKaydirici.ScrollToEnd, DispatcherPriority.Background);
        }
    }
}
