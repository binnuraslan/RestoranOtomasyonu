using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Threading;
using RestoranOtomasyonu.Desktop.ViewModels.Yonetim;

namespace RestoranOtomasyonu.Desktop.Views.Yonetim;

public partial class YapayZekaView : UserControl
{
    private YapayZekaViewModel? _izlenen;

    public YapayZekaView()
    {
        InitializeComponent();
    }

    /// <summary>Yeni balon eklenince sohbet en alta kaydırılır.</summary>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_izlenen is not null)
        {
            _izlenen.Balonlar.CollectionChanged -= BalonlarDegisti;
        }

        _izlenen = DataContext as YapayZekaViewModel;
        if (_izlenen is not null)
        {
            _izlenen.Balonlar.CollectionChanged += BalonlarDegisti;
        }
    }

    private void BalonlarDegisti(object? gonderen, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
        {
            Dispatcher.UIThread.Post(SohbetKaydirici.ScrollToEnd, DispatcherPriority.Background);
        }
    }
}
