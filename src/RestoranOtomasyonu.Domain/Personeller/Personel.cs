using System.Text.RegularExpressions;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Personeller;

/// <summary>
/// Restoran çalışanlarının soyut temel sınıfı. Garson, aşçı, kasiyer ve yönetici bu sınıftan türer;
/// her biri <see cref="Yetkiler"/> ve <see cref="RolAdi"/> özelliklerini kendine göre uygular (çok biçimlilik).
/// </summary>
/// <remarks>
/// Veritabanında tüm türler tek bir "Personeller" tablosunda, tür ayırt edici bir sütunla tutulur
/// (Table-per-Hierarchy kalıtım eşlemesi).
/// </remarks>
public abstract partial class Personel : YumusakSilinebilirVarlik
{
    public const int AdEnUzun = 50;
    public const int KullaniciAdiEnKisa = 3;
    public const int KullaniciAdiEnUzun = 30;
    public const int ParolaOzetiEnUzun = 256;

    /// <summary>Entity Framework Core'un nesneyi veritabanından oluşturabilmesi için.</summary>
    protected Personel()
    {
    }

    /// <param name="parolaOzeti">
    /// Parolanın kendisi değil, iş katmanında tuzlanarak üretilmiş özeti (hash).
    /// Domain katmanı parolanın açık hâlini hiçbir zaman görmez.
    /// </param>
    protected Personel(string ad, string soyad, string kullaniciAdi, string parolaOzeti, DateOnly iseGirisTarihi, string? telefon = null)
    {
        BilgileriGuncelle(ad, soyad, telefon);
        KullaniciAdiniDegistir(kullaniciAdi);
        ParolaOzetiniDegistir(parolaOzeti);
        IseGirisTarihi = iseGirisTarihi;
        AktifMi = true;
    }

    public string Ad { get; private set; } = null!;

    public string Soyad { get; private set; } = null!;

    /// <summary>Giriş ekranında kullanılan, küçük harfe çevrilmiş benzersiz ad.</summary>
    public string KullaniciAdi { get; private set; } = null!;

    public string ParolaOzeti { get; private set; } = null!;

    /// <summary>
    /// Parola yönetici tarafından belirlendiyse (yeni personel ya da sıfırlama) personel ilk girişte
    /// kendi parolasını belirlemek zorundadır; o zamana kadar hiçbir işlem yapamaz.
    /// </summary>
    public bool ParolaDegistirilmeli { get; private set; }

    /// <summary>"05321234567" biçiminde telefon; isteğe bağlı.</summary>
    public string? Telefon { get; private set; }

    public DateOnly IseGirisTarihi { get; private set; }

    /// <summary>Pasif personel giriş yapamaz ve hiçbir işlem için yetkili sayılmaz.</summary>
    public bool AktifMi { get; private set; }

    public string AdSoyad => $"{Ad} {Soyad}";

    /// <summary>Personel türünün kullanıcıya gösterilen adı (ör. "Garson").</summary>
    public abstract string RolAdi { get; }

    /// <summary>Bu personel türünün yapabildiği işlemler.</summary>
    public abstract IReadOnlySet<Yetki> Yetkiler { get; }

    /// <summary>
    /// Uzun süre işlem yapılmayınca oturumu kendiliğinden kapanır mı? Ortak kullanılan kasa ve garson
    /// bilgisayarlarında başkasının adına işlem yapılmasını önler; türler gerekirse ezer (override).
    /// </summary>
    public virtual bool OturumZamanAsiminaUgrarMi => true;

    /// <summary>Personelin, aktif olmak şartıyla, verilen yetkiye sahip olup olmadığını söyler.</summary>
    public bool YetkisiVarMi(Yetki yetki)
    {
        return AktifMi && !SilindiMi && Yetkiler.Contains(yetki);
    }

    /// <summary>Yetki yoksa işlemi durdurur.</summary>
    /// <exception cref="YetkisizIslemIstisnasi">Personel bu yetkiye sahip değilse ya da aktif değilse.</exception>
    public void YetkiKontrolEt(Yetki yetki)
    {
        if (!YetkisiVarMi(yetki))
        {
            throw new YetkisizIslemIstisnasi(this, yetki);
        }
    }

    public void BilgileriGuncelle(string ad, string soyad, string? telefon)
    {
        Ad = Kontrol.Metin(ad, "Ad", AdEnUzun);
        Soyad = Kontrol.Metin(soyad, "Soyad", AdEnUzun);
        Telefon = Kontrol.Telefon(telefon, "Telefon", zorunlu: false);
    }

    /// <summary>
    /// Kullanıcı adını küçük harfe çevirip doğrular. Yalnızca İngilizce harf, rakam, nokta ve alt çizgi
    /// kabul edilir; böylece klavye düzeninden kaynaklı giriş sorunları yaşanmaz.
    /// </summary>
    public void KullaniciAdiniDegistir(string kullaniciAdi)
    {
        var temiz = Kontrol.Metin(kullaniciAdi, "Kullanıcı adı", KullaniciAdiEnUzun).ToLowerInvariant();
        if (!KullaniciAdiKalibi().IsMatch(temiz))
        {
            throw new GecersizDegerIstisnasi(
                "Kullanıcı adı",
                $"Kullanıcı adı {KullaniciAdiEnKisa}-{KullaniciAdiEnUzun} karakter olmalı ve yalnızca İngilizce harf, rakam, nokta (.) ve alt çizgi (_) içermelidir.");
        }

        KullaniciAdi = temiz;
    }

    /// <param name="parolaOzeti">Yeni parolanın özeti.</param>
    /// <param name="geciciMi">
    /// Parolayı yönetici belirlediyse <c>true</c>: personel ilk girişte parolasını değiştirmek zorunda kalır.
    /// Personel kendi parolasını değiştirdiğinde <c>false</c>.
    /// </param>
    public void ParolaOzetiniDegistir(string parolaOzeti, bool geciciMi = false)
    {
        ParolaOzeti = Kontrol.Metin(parolaOzeti, "Parola özeti", ParolaOzetiEnUzun);
        ParolaDegistirilmeli = geciciMi;
    }

    public void Pasiflestir()
    {
        if (!AktifMi)
        {
            throw new GecersizIslemIstisnasi($"{AdSoyad} zaten pasif.");
        }

        AktifMi = false;
    }

    public void Aktiflestir()
    {
        if (AktifMi)
        {
            throw new GecersizIslemIstisnasi($"{AdSoyad} zaten aktif.");
        }

        if (SilindiMi)
        {
            throw new GecersizIslemIstisnasi("Silinmiş bir personel aktifleştirilemez; önce geri yükleyin.");
        }

        AktifMi = true;
    }

    /// <summary>Silinen personel aynı anda pasifleştirilir; geri yüklense bile ayrıca aktifleştirilmesi gerekir.</summary>
    public override void Sil(DateTime zaman)
    {
        base.Sil(zaman);
        AktifMi = false;
    }

    public override string ToString()
    {
        return $"{AdSoyad} ({RolAdi})";
    }

    [GeneratedRegex("^[a-z0-9._]{3,30}$")]
    private static partial Regex KullaniciAdiKalibi();
}
