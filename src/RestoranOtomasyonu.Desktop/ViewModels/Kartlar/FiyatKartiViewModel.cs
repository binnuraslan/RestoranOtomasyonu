using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

public sealed record FiyatSonucu(Para YeniFiyat);

/// <summary>Ürünün fiyatını değiştirmeden önce yeni fiyatı ve değişim yüzdesini gösteren kart.</summary>
public sealed partial class FiyatKartiViewModel(string urunAdi, Para eskiFiyat) : KartViewModel<FiyatSonucu>
{
    public string Baslik { get; } = $"{urunAdi} · Fiyatı değiştir";

    public string EskiFiyatMetni { get; } = $"Şu anki fiyat: {eskiFiyat}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SonucMetni))]
    [NotifyCanExecuteChangedFor(nameof(KaydetCommand))]
    public partial string YeniFiyatMetni { get; set; } = string.Empty;

    /// <summary>"₺320,00 → ₺350,00 (%9,4 artış)" ya da yazılan değerdeki hata.</summary>
    public string SonucMetni
    {
        get
        {
            if (string.IsNullOrWhiteSpace(YeniFiyatMetni))
            {
                return "Açık siparişlerdeki ürünler eklendikleri fiyatla kalır.";
            }

            if (!Oku(out var yeni))
            {
                return "Geçerli bir fiyat yazın (ör. 350 ya da 349,90).";
            }

            if (yeni == eskiFiyat)
            {
                return "Yeni fiyat şu ankiyle aynı.";
            }

            var yuzde = eskiFiyat.SifirMi ? 0 : (yeni.Tutar - eskiFiyat.Tutar) / eskiFiyat.Tutar * 100;
            var yon = yeni > eskiFiyat ? "artış" : "indirim";
            return $"{eskiFiyat} → {yeni} (%{Math.Abs(yuzde):0.#} {yon})";
        }
    }

    private bool Kaydedilebilir() => Oku(out var yeni) && !yeni.SifirMi && yeni != eskiFiyat;

    [RelayCommand(CanExecute = nameof(Kaydedilebilir))]
    private void Kaydet()
    {
        if (Oku(out var yeni))
        {
            Tamamla(new FiyatSonucu(yeni));
        }
    }

    private bool Oku(out Para fiyat) => Para.TryParse(YeniFiyatMetni, out fiyat);
}
