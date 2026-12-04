using RestoranOtomasyonu.Domain.Istisnalar;

namespace RestoranOtomasyonu.Domain.Ortak;

/// <summary>
/// Hem denetlenen hem de yumuşak silinebilen varlıkların temel sınıfı
/// (personel, ürün, masa, malzeme gibi tanım kayıtları).
/// </summary>
public abstract class YumusakSilinebilirVarlik : DenetlenebilirVarlik, IYumusakSilinebilir
{
    public bool SilindiMi { get; private set; }

    public DateTime? SilinmeZamani { get; private set; }

    /// <summary>Kaydı silindi olarak işaretler.</summary>
    /// <exception cref="GecersizIslemIstisnasi">Kayıt zaten silinmişse.</exception>
    public virtual void Sil(DateTime zaman)
    {
        if (SilindiMi)
        {
            throw new GecersizIslemIstisnasi("Kayıt zaten silinmiş.");
        }

        SilinmeZamani = Kontrol.Utc(zaman, "Silinme zamanı");
        SilindiMi = true;
    }

    /// <summary>Silinmiş kaydı geri getirir.</summary>
    /// <exception cref="GecersizIslemIstisnasi">Kayıt silinmemişse.</exception>
    public virtual void GeriYukle()
    {
        if (!SilindiMi)
        {
            throw new GecersizIslemIstisnasi("Kayıt silinmemiş; geri yüklenecek bir şey yok.");
        }

        SilindiMi = false;
        SilinmeZamani = null;
    }
}
