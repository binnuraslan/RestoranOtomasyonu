using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Ortak;

/// <summary>
/// İş servislerinin her işlemde ihtiyaç duyduğu ortak adımları tek yerde toplar: işlemi yapanın oturumu ve
/// yetkisi, gerekirse yönetici onayı, işlem günlüğüne yazma, şu anki zaman ve kaydetme.
/// </summary>
/// <remarks>
/// Her servis metodu işe <see cref="PersonelAsync(Yetki, CancellationToken)"/> ile başlar. Yetki denetimi arayüzde
/// butonları gizlemekle bırakılmaz; böylece arayüzde bir hata olsa bile yetkisiz işlem yapılamaz.
/// </remarks>
public sealed class IslemBaglami(
    Oturum oturum,
    IDepo<Personel> personeller,
    IDepo<IslemKaydi> islemKayitlari,
    IUnitOfWork unitOfWork,
    IParolaOzetleyici parolaOzetleyici,
    GirisDenemeSayaci denemeSayaci,
    TimeProvider saat)
{
    /// <summary>Şu anki zaman (UTC).</summary>
    public DateTime Simdi => saat.GetUtcNow().UtcDateTime;

    /// <summary>Oturumdaki personeli, verilen yetkiye sahip olduğunu doğrulayarak getirir.</summary>
    /// <exception cref="OturumGerekliIstisnasi">Oturum yoksa, zaman aşımına uğradıysa ya da hesap kapatıldıysa.</exception>
    /// <exception cref="ParolaDegistirilmeliIstisnasi">Personel önce kendi parolasını belirlemeliyse.</exception>
    /// <exception cref="YetkisizIslemIstisnasi">Personelin yetkisi yoksa.</exception>
    public Task<Personel> PersonelAsync(Yetki yetki, CancellationToken iptal = default)
    {
        return PersonelAsync([yetki], iptal);
    }

    /// <summary>Oturumdaki personeli, verilen yetkilerden en az birine sahip olduğunu doğrulayarak getirir.</summary>
    /// <inheritdoc cref="PersonelAsync(Yetki, CancellationToken)"/>
    public async Task<Personel> PersonelAsync(IReadOnlyCollection<Yetki> yetkilerdenBiri, CancellationToken iptal = default)
    {
        var kullanici = oturum.Kullanici ?? throw new OturumGerekliIstisnasi("Bu işlem için giriş yapmalısınız.");
        if (oturum.ZamanAsimiDolduMu())
        {
            await OturumuKapatAsync(OturumKapanmaNedeni.ZamanAsimi, iptal);
            throw new OturumGerekliIstisnasi("Uzun süre işlem yapılmadığı için oturum kapandı; yeniden giriş yapın.");
        }

        var personel = await personeller.GetirAsync(kullanici.PersonelId, iptal);
        if (personel is null || !personel.AktifMi)
        {
            oturum.Kapat(OturumKapanmaNedeni.HesapKapatildi);
            throw new OturumGerekliIstisnasi("Hesabınız pasifleştirildiği ya da silindiği için oturum kapatıldı.");
        }

        if (personel.ParolaDegistirilmeli)
        {
            throw new ParolaDegistirilmeliIstisnasi();
        }

        if (!yetkilerdenBiri.Any(personel.YetkisiVarMi))
        {
            throw new YetkisizIslemIstisnasi(personel, yetkilerdenBiri.First());
        }

        // Kullanıcı etkinliği burada kaydedilmez: ekranların kendiliğinden yenilenmesi de servis çağırır ve
        // oturumu sonsuza kadar açık tutardı. Etkinliği arayüz, gerçek fare ve klavye kullanımında bildirir.
        return personel;
    }

    /// <summary>
    /// Yönetici onayı gereken bir işlemde onaylayan personeli belirler. İşlemi yapanın yetkisi varsa
    /// (ör. yönetici kendi oturumunda) onay gerekmez ve kendisi döner; yoksa onay bilgileri doğrulanır.
    /// </summary>
    /// <param name="isteyen">İşlemi başlatan, oturumdaki personel.</param>
    /// <param name="yetki">İşlemin gerektirdiği yetki (ör. iptal ve indirim).</param>
    /// <param name="onay">Yerinde onay veren yöneticinin kullanıcı adı ve parolası.</param>
    /// <exception cref="YetkisizIslemIstisnasi">
    /// İsteyenin yetkisi yoksa ve onay verilmediyse (arayüz bu durumda onay penceresini açar)
    /// ya da onaylayanın da yetkisi yoksa.
    /// </exception>
    /// <exception cref="GirisBasarisizIstisnasi">Onay bilgileri hatalıysa ya da onaylayanın girişi kilitliyse.</exception>
    /// <remarks>
    /// Hatalı onay denemeleri girişteki gibi sayılır ve günlüğe yazılır; böylece onay penceresi
    /// yönetici parolasını denemek için kullanılamaz. Bu metot, işlemin kendisi değişiklik yapmadan önce çağrılmalıdır.
    /// </remarks>
    public async Task<Personel> OnaylayanAsync(Personel isteyen, Yetki yetki, YoneticiOnayi? onay, CancellationToken iptal = default)
    {
        if (onay is null || isteyen.YetkisiVarMi(yetki))
        {
            isteyen.YetkiKontrolEt(yetki);
            return isteyen;
        }

        var kullaniciAdi = GirisDenemeSayaci.Anahtar(onay.KullaniciAdi ?? string.Empty);
        if (kullaniciAdi.Length == 0 || string.IsNullOrEmpty(onay.Parola))
        {
            throw new GecersizDegerIstisnasi("Onay", "Onaylayan yöneticinin kullanıcı adı ve parolası girilmelidir.");
        }

        if (denemeSayaci.KalanKilitSuresi(kullaniciAdi) is { } kalan)
        {
            throw new GirisBasarisizIstisnasi(GirisDenemeSayaci.KilitMesaji(kalan));
        }

        var onaylayan = (await personeller.ListeleAsync(p => p.KullaniciAdi == kullaniciAdi, iptal)).FirstOrDefault();
        if (!ParolaDogruMu(onaylayan, onay.Parola))
        {
            var kilitlendi = denemeSayaci.HataliDenemeKaydet(kullaniciAdi);
            Gunluge(IslemTuru.BasariliOlmayanGiris, onaylayan, kullaniciAdi, $"Yönetici onayında hatalı parola (isteyen: {isteyen.AdSoyad}).");
            if (kilitlendi)
            {
                Gunluge(IslemTuru.GirisKilitlendi, onaylayan, kullaniciAdi, "Art arda hatalı onay denemeleri.");
            }

            await unitOfWork.KaydetAsync(iptal);
            throw new GirisBasarisizIstisnasi(
                kilitlendi ? GirisDenemeSayaci.KilitMesaji(GirisDenemeSayaci.KilitSuresi) : "Onaylayan kullanıcı adı ya da parola hatalı.");
        }

        if (!onaylayan!.AktifMi)
        {
            throw new GirisBasarisizIstisnasi("Onaylayan hesap pasif durumda.");
        }

        denemeSayaci.Sifirla(kullaniciAdi);
        onaylayan.YetkiKontrolEt(yetki);
        return onaylayan;
    }

    /// <summary>İşlem günlüğüne bir kayıt ekler; işlemle birlikte, aynı <see cref="KaydetAsync"/> çağrısıyla kaydedilir.</summary>
    /// <param name="personel">İşlemi yapan (yönetici onaylı işlemlerde onaylayan) personel.</param>
    /// <param name="isteyen">Yönetici onaylı işlemlerde işlemi başlatan personel; açıklamaya eklenir.</param>
    public void Gunluge(IslemTuru tur, Personel personel, string aciklama, Personel? isteyen = null)
    {
        if (isteyen is not null && !isteyen.AyniKayitMi(personel))
        {
            aciklama = $"{aciklama} (isteyen: {isteyen.AdSoyad})";
        }

        Gunluge(tur, personel, personel.KullaniciAdi, aciklama);
    }

    internal void Gunluge(IslemTuru tur, Personel? personel, string kullaniciAdi, string aciklama)
    {
        islemKayitlari.Ekle(new IslemKaydi(
            tur,
            personel,
            Kisalt(kullaniciAdi, IslemKaydi.KullaniciAdiEnUzun),
            Kisalt(aciklama, IslemKaydi.AciklamaEnUzun),
            Simdi));
    }

    /// <summary>Parolayı doğrular. Kullanıcı yoksa da aynı süren bir doğrulama yapılır (bkz. <see cref="ZamanlamaOzeti"/>).</summary>
    internal bool ParolaDogruMu(Personel? personel, string parola)
    {
        if (personel is null)
        {
            parolaOzetleyici.Dogrula(parola, ZamanlamaOzeti);
            return false;
        }

        return parolaOzetleyici.Dogrula(parola, personel.ParolaOzeti);
    }

    /// <summary>Oturumu kapatır ve günlüğe yazar.</summary>
    internal async Task OturumuKapatAsync(OturumKapanmaNedeni neden, CancellationToken iptal)
    {
        var kapanan = oturum.Kapat(neden);
        if (kapanan is null)
        {
            return;
        }

        var personel = await personeller.GetirAsync(kapanan.PersonelId, iptal);
        var (tur, aciklama) = neden == OturumKapanmaNedeni.ZamanAsimi
            ? (IslemTuru.OturumZamanAsimi, $"{(int)oturum.ZamanAsimi.TotalMinutes} dakika işlem yapılmadığı için oturum kapandı.")
            : (IslemTuru.CikisYapildi, "Çıkış yapıldı.");
        Gunluge(tur, personel, kapanan.KullaniciAdi, aciklama);
        await unitOfWork.KaydetAsync(iptal);
    }

    public Task KaydetAsync(CancellationToken iptal = default)
    {
        return unitOfWork.KaydetAsync(iptal);
    }

    /// <summary>
    /// Olmayan bir kullanıcı adıyla girişte doğrulanan, hiçbir parolayla eşleşmeyen geçerli biçimli özet.
    /// Böylece yanıt süresi, kullanıcı adının var olup olmadığını ele vermez.
    /// </summary>
    private const string ZamanlamaOzeti = "pbkdf2-sha512$210000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

    private static string Kisalt(string metin, int enUzun)
    {
        return metin.Length <= enUzun ? metin : string.Concat(metin.AsSpan(0, enUzun - 1), "…");
    }
}
