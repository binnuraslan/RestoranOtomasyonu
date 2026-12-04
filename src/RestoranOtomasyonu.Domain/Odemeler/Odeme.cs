using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Domain.Odemeler;

/// <summary>Ödemenin alındığı yöntem (raporlarda gruplama için).</summary>
public enum OdemeYontemi
{
    Nakit,
    Kart,
}

/// <summary>
/// Bir siparişe yapılan ödemenin soyut temel sınıfı. Nakit ve kart ödemeleri bu sınıftan türer;
/// her biri fişte nasıl görüneceğini <see cref="FisAciklamasi"/> ile kendisi belirler (çok biçimlilik).
/// </summary>
/// <remarks>
/// Bir sipariş birden çok ödemeyle kapatılabilir (hesap bölme: biri nakit, biri kart).
/// Veritabanında tek "Odemeler" tablosunda tür ayırt edici sütunla tutulur (Table-per-Hierarchy).
/// Ödemeler oluşturulduktan sonra değiştirilemez.
/// </remarks>
public abstract class Odeme : Varlik
{
    protected Odeme()
    {
    }

    /// <exception cref="YetkisizIslemIstisnasi">Ödemeyi alan personelin yetkisi yoksa.</exception>
    /// <exception cref="GecersizDegerIstisnasi">Tutar sıfırsa.</exception>
    protected Odeme(Para tutar, Personel alan, DateTime zaman)
    {
        alan.YetkiKontrolEt(Yetki.OdemeAlma);
        if (tutar.SifirMi)
        {
            throw new GecersizDegerIstisnasi("Ödeme tutarı", "Ödeme tutarı sıfırdan büyük olmalıdır.");
        }

        Tutar = tutar;
        AlanPersonel = alan;
        AlanPersonelId = alan.Id;
        Zaman = Kontrol.Utc(zaman, "Ödeme zamanı");
    }

    public int SiparisId { get; private set; }

    /// <summary>Siparişin hesabından düşülen tutar.</summary>
    public Para Tutar { get; private set; }

    public int AlanPersonelId { get; private set; }

    public Personel AlanPersonel { get; private set; } = null!;

    public DateTime Zaman { get; private set; }

    public abstract OdemeYontemi Yontem { get; }

    /// <summary>Ödemenin fişte görünecek satırı.</summary>
    public abstract string FisAciklamasi();

    public override string ToString()
    {
        return FisAciklamasi();
    }
}
