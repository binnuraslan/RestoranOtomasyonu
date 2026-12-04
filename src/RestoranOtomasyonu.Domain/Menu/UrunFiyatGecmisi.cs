using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Menu;

/// <summary>
/// Bir ürünün fiyat değişikliği kaydı. Fiyat her değiştiğinde <see cref="Urun"/> tarafından
/// otomatik oluşturulur; raporlarda "zam geçmişi" olarak gösterilir. Sonradan değiştirilemez.
/// </summary>
public class UrunFiyatGecmisi : Varlik
{
    private UrunFiyatGecmisi()
    {
    }

    internal UrunFiyatGecmisi(Para eskiFiyat, Para yeniFiyat, DateTime degisimZamani)
    {
        EskiFiyat = eskiFiyat;
        YeniFiyat = yeniFiyat;
        DegisimZamani = Kontrol.Utc(degisimZamani, "Değişim zamanı");
    }

    public int UrunId { get; private set; }

    public Para EskiFiyat { get; private set; }

    public Para YeniFiyat { get; private set; }

    public DateTime DegisimZamani { get; private set; }

    /// <summary>Değişim yüzdesi (ör. %12,5 zam için 12,5; indirimde eksi).</summary>
    public decimal DegisimYuzdesi =>
        EskiFiyat.SifirMi ? 0 : decimal.Round((YeniFiyat.Tutar - EskiFiyat.Tutar) / EskiFiyat.Tutar * 100, 2);
}
