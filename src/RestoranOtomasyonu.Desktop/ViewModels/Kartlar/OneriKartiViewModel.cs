using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.AI.Hizmetler;
using RestoranOtomasyonu.Business.Menu;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

/// <summary>Garsona yapay zekanın ürün önerilerini gösteren kart; seçilen ürün adisyona eklenir.</summary>
public sealed partial class OneriKartiViewModel(string masaAdi, IReadOnlyList<MenuOnerisi> oneriler, string saglayiciAdi)
    : KartViewModel<MenuUrunu>
{
    public string Baslik { get; } = $"{masaAdi} · Öneriler";

    public string Aciklama { get; } = $"{saglayiciAdi} masanın siparişine bakarak önerdi. Eklemek için ürüne dokunun.";

    public IReadOnlyList<MenuOnerisi> Oneriler { get; } = oneriler;

    [RelayCommand]
    private void Sec(MenuOnerisi oneri) => Tamamla(oneri.Urun);
}
