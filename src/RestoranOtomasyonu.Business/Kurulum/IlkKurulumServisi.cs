using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Kurulum;

/// <summary>
/// Uygulamanın ilk açılışında, veritabanında hiç personel yokken yapılacak kurulumu yönetir:
/// ya yalnızca bir yönetici hesabıyla boş başlangıç ya da örnek veriyle hazır bir restoran.
/// </summary>
public sealed class IlkKurulumServisi(
    IDepo<Personel> personeller,
    IUnitOfWork unitOfWork,
    IParolaOzetleyici parolaOzetleyici,
    IOrnekVeriYukleyici ornekVeriYukleyici,
    TimeProvider saat)
{
    /// <summary>Örnek verideki tüm personel hesaplarının ortak parolası (README'de yazılıdır).</summary>
    public const string OrnekVeriParolasi = "Ruhirevan2026";

    /// <summary>Veritabanında hiç personel yoksa kurulum gereklidir.</summary>
    public async Task<bool> KurulumGerekliMiAsync(CancellationToken iptal = default)
    {
        return !await personeller.VarMiAsync(_ => true, iptal);
    }

    /// <summary>Boş bir restoranı ilk yönetici hesabıyla başlatır.</summary>
    /// <exception cref="GecersizIslemIstisnasi">Kurulum daha önce yapılmışsa.</exception>
    /// <exception cref="GecersizDegerIstisnasi">Bilgiler ya da parola kurallara uymuyorsa, parolalar eşleşmiyorsa.</exception>
    public async Task<Yonetici> BosKurulumYapAsync(
        string ad,
        string soyad,
        string kullaniciAdi,
        string parola,
        string parolaTekrar,
        CancellationToken iptal = default)
    {
        await KurulumYapilmamisOlmaliAsync(iptal);
        ParolaKurali.Denetle(parola);
        if (parola != parolaTekrar)
        {
            throw new GecersizDegerIstisnasi("Parola tekrarı", "Parolalar eşleşmiyor.");
        }

        var bugun = DateOnly.FromDateTime(saat.GetLocalNow().DateTime);
        var yonetici = new Yonetici(ad, soyad, kullaniciAdi, parolaOzetleyici.Ozetle(parola), bugun);
        personeller.Ekle(yonetici);
        await unitOfWork.KaydetAsync(iptal);
        return yonetici;
    }

    /// <summary>Veritabanını örnek veriyle doldurur. Tüm örnek hesapların parolası <see cref="OrnekVeriParolasi"/>'dır.</summary>
    /// <exception cref="GecersizIslemIstisnasi">Kurulum daha önce yapılmışsa.</exception>
    public async Task OrnekVeriyleKurAsync(IProgress<OrnekVeriIlerlemesi>? ilerleme = null, CancellationToken iptal = default)
    {
        await KurulumYapilmamisOlmaliAsync(iptal);
        await ornekVeriYukleyici.YukleAsync(() => parolaOzetleyici.Ozetle(OrnekVeriParolasi), ilerleme, iptal);
    }

    private async Task KurulumYapilmamisOlmaliAsync(CancellationToken iptal)
    {
        if (!await KurulumGerekliMiAsync(iptal))
        {
            throw new GecersizIslemIstisnasi("Kurulum daha önce yapılmış; veritabanında personel kayıtları var.");
        }
    }
}
