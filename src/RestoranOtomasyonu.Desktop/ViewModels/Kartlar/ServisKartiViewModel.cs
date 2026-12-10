using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Mutfak;
using RestoranOtomasyonu.Desktop.Altyapi;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

/// <summary>Servis kartındaki bir ürün.</summary>
public sealed class ServisSatiri(MutfakKalemi kalem, TimeProvider saat) : GuncellenenOge<MutfakKalemi>(kalem)
{
    public string Urun => $"{Model.Adet} × {Model.UrunAdi}";

    public string Masa => Model.MasaAdi;

    public string? Not => Model.Not;

    public bool NotVar => Not is not null;

    public string AltMetin => Model.HazirOlmaZamani is { } hazir
        ? $"{Model.GarsonAdi} · hazır: {Sureler.Once(saat.GetUtcNow().UtcDateTime - hazir)}"
        : Model.GarsonAdi;
}

/// <summary>Kart yanıtsız kapanır; servis işlemleri kart açıkken tek tek yapılır.</summary>
public sealed record ServisSonucu;

/// <summary>
/// Tüm masaların servis edilmeyi bekleyen ürünleri. Dokunulan ürün "servis edildi" olur; liste boşalınca
/// kart kendiliğinden kapanır.
/// </summary>
/// <param name="servisEt">Ürünü servis edildi olarak işaretler; hata olursa mesajını döndürür.</param>
public sealed partial class ServisKartiViewModel(Func<MutfakKalemi, Task<string?>> servisEt, TimeProvider saat)
    : KartViewModel<ServisSonucu>
{
    public ObservableCollection<ServisSatiri> Satirlar { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HataVar))]
    public partial string? HataMesaji { get; private set; }

    public bool HataVar => HataMesaji is not null;

    public void Guncelle(IReadOnlyList<MutfakKalemi> kalemler)
    {
        Satirlar.Esitle(kalemler, k => k.KalemId, k => new ServisSatiri(k, saat));
        if (Satirlar.Count == 0)
        {
            Iptal();
        }
    }

    [RelayCommand]
    private async Task ServisEdildiAsync(ServisSatiri satir)
    {
        HataMesaji = await servisEt(satir.Model);
        if (HataVar)
        {
            return;
        }

        Satirlar.Remove(satir);
        if (Satirlar.Count == 0)
        {
            Iptal();
        }
    }
}
