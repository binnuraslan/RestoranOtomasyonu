using System.Globalization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>Üst şeritteki Türkiye saatine göre tarih ve saat; yarım dakikada bir yenilenir.</summary>
public sealed partial class SaatGostergesi : ObservableObject
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    private readonly TimeProvider _saat;

    public SaatGostergesi(TimeProvider saat)
    {
        _saat = saat;
        Yenile();
        new DispatcherTimer(TimeSpan.FromSeconds(30), DispatcherPriority.Background, (_, _) => Yenile()).Start();
    }

    [ObservableProperty]
    public partial string Saat { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Tarih { get; private set; } = string.Empty;

    private void Yenile()
    {
        var simdi = YerelSaat.Cevir(_saat.GetUtcNow().UtcDateTime);
        Saat = simdi.ToString("HH:mm", Turkce);
        Tarih = simdi.ToString("d MMMM dddd", Turkce);
    }
}
