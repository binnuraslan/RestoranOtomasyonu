using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Siparisler;

/// <summary>
/// Siparişteki bir satır: hangi üründen kaç adet, hangi fiyattan ve mutfakta hangi aşamada.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="BirimFiyat"/>, ürün eklendiği andaki fiyatın kopyasıdır. Ürünün fiyatı sonradan
/// değişse bile eski siparişlerin tutarı ve raporlar değişmez.
/// </para>
/// <para>
/// Durum değişiklikleri bir geçiş tablosuyla denetlenir: ör. hazır olmayan bir kalem servis edilemez,
/// servis edilmiş bir kalem yeniden hazırlanamaz.
/// </para>
/// </remarks>
public class SiparisKalemi : Varlik
{
    public const int NotEnUzun = 150;
    public const int IptalNedeniEnUzun = 250;
    public const int EnFazlaAdet = 99;

    /// <summary>Her durumdan hangi durumlara geçilebileceğini tanımlayan tablo.</summary>
    private static readonly IReadOnlyDictionary<KalemDurumu, KalemDurumu[]> IzinVerilenGecisler =
        new Dictionary<KalemDurumu, KalemDurumu[]>
        {
            [KalemDurumu.Beklemede] = [KalemDurumu.MutfakSirasinda, KalemDurumu.IptalEdildi],
            [KalemDurumu.MutfakSirasinda] = [KalemDurumu.Hazirlaniyor, KalemDurumu.IptalEdildi],
            [KalemDurumu.Hazirlaniyor] = [KalemDurumu.Hazir, KalemDurumu.IptalEdildi],
            [KalemDurumu.Hazir] = [KalemDurumu.ServisEdildi, KalemDurumu.IptalEdildi],
            [KalemDurumu.ServisEdildi] = [KalemDurumu.IptalEdildi],
            [KalemDurumu.IptalEdildi] = [],
        };

    private SiparisKalemi()
    {
    }

    internal SiparisKalemi(Urun urun, int adet, string? not, DateTime eklenmeZamani)
    {
        Urun = urun;
        UrunId = urun.Id;
        BirimFiyat = urun.Fiyat;
        AdetDegistir(adet);
        Not = Kontrol.IstegeBagliMetin(not, "Not", NotEnUzun);
        EklenmeZamani = Kontrol.Utc(eklenmeZamani, "Eklenme zamanı");
        Durum = KalemDurumu.Beklemede;
    }

    public int SiparisId { get; private set; }

    public int UrunId { get; private set; }

    public Urun Urun { get; private set; } = null!;

    /// <summary>Ürünün siparişe eklendiği andaki fiyatı.</summary>
    public Para BirimFiyat { get; private set; }

    public int Adet { get; private set; }

    /// <summary>Mutfak için not (ör. "acısız", "az pişmiş").</summary>
    public string? Not { get; private set; }

    public KalemDurumu Durum { get; private set; }

    public DateTime EklenmeZamani { get; private set; }

    public DateTime? GonderilmeZamani { get; private set; }

    public DateTime? HazirlanmaBaslangici { get; private set; }

    public DateTime? HazirOlmaZamani { get; private set; }

    public DateTime? ServisZamani { get; private set; }

    public string? IptalNedeni { get; private set; }

    public Para Tutar => BirimFiyat * Adet;

    public bool BeklemedeMi => Durum == KalemDurumu.Beklemede;

    public bool IptalEdildiMi => Durum == KalemDurumu.IptalEdildi;

    /// <summary>Kalem mutfakta mı (gönderilmiş ama henüz hazır değil)?</summary>
    public bool MutfaktaMi => Durum is KalemDurumu.MutfakSirasinda or KalemDurumu.Hazirlaniyor;

    /// <summary>Aşçı kalemi hazırlamaya aldı.</summary>
    public void HazirlamayaBasla(DateTime zaman)
    {
        DurumDegistir(KalemDurumu.Hazirlaniyor);
        HazirlanmaBaslangici = Kontrol.Utc(zaman, "Zaman");
    }

    /// <summary>Aşçı kalemi hazır olarak işaretledi; garson ekranında servis için görünür.</summary>
    public void HazirOlarakIsaretle(DateTime zaman)
    {
        DurumDegistir(KalemDurumu.Hazir);
        HazirOlmaZamani = Kontrol.Utc(zaman, "Zaman");
    }

    /// <summary>
    /// Aşçının yanlışlıkla yaptığı son ilerletmeyi geri alır: hazır → hazırlanıyor, hazırlanıyor → mutfak sırasında.
    /// </summary>
    /// <param name="beklenenDurum">
    /// Ekranda görünen durum. Kalem bu arada ilerlediyse (ör. garson servis ettiyse) geri alma reddedilir.
    /// </param>
    /// <remarks>
    /// Geri dönüşler bilerek <see cref="IzinVerilenGecisler"/> tablosuna eklenmedi; yoksa normal ilerletme
    /// metotlarıyla da (ör. hazır bir kaleme yeniden "hazırlamaya başla") geri gidilebilirdi.
    /// </remarks>
    /// <exception cref="GecersizIslemIstisnasi">Kalem beklenen durumda değilse ya da geri alınabilecek bir aşamada değilse.</exception>
    public void MutfakAdiminiGeriAl(KalemDurumu beklenenDurum)
    {
        if (Durum != beklenenDurum)
        {
            throw new GecersizIslemIstisnasi($"{this} geri alınamaz; bu arada \"{Durum.GorunenAd()}\" durumuna geçti.");
        }

        switch (Durum)
        {
            case KalemDurumu.Hazir:
                Durum = KalemDurumu.Hazirlaniyor;
                HazirOlmaZamani = null;
                break;
            case KalemDurumu.Hazirlaniyor:
                Durum = KalemDurumu.MutfakSirasinda;
                HazirlanmaBaslangici = null;
                break;
            default:
                throw new GecersizIslemIstisnasi($"{this} kalemi \"{Durum.GorunenAd()}\" durumundan geri alınamaz.");
        }
    }

    public void ServisEdildiOlarakIsaretle(DateTime zaman)
    {
        DurumDegistir(KalemDurumu.ServisEdildi);
        ServisZamani = Kontrol.Utc(zaman, "Zaman");
    }

    /// <summary>Mutfağa gönderilmesinden bu yana geçen süre (hazırsa hazırlanma süresi).</summary>
    public TimeSpan? MutfaktaGecenSure(DateTime simdi)
    {
        return GonderilmeZamani is null ? null : (HazirOlmaZamani ?? simdi) - GonderilmeZamani.Value;
    }

    /// <summary>Kalem mutfakta, ürünün ortalama hazırlama süresinden uzun süredir bekliyor mu?</summary>
    public bool GecikmisMi(DateTime simdi)
    {
        return MutfaktaMi && MutfaktaGecenSure(simdi) > TimeSpan.FromMinutes(Urun.HazirlamaSuresiDakika);
    }

    public override string ToString()
    {
        return $"{Adet} × {Urun.Ad}";
    }

    internal void AdetDegistir(int adet)
    {
        Adet = Kontrol.Aralikta(adet, 1, EnFazlaAdet, "Adet");
    }

    internal void NotDegistir(string? not)
    {
        Not = Kontrol.IstegeBagliMetin(not, "Not", NotEnUzun);
    }

    internal void MutfagaGonder(DateTime zaman)
    {
        DurumDegistir(KalemDurumu.MutfakSirasinda);
        GonderilmeZamani = Kontrol.Utc(zaman, "Zaman");
    }

    internal void IptalEt(string neden)
    {
        var temizNeden = Kontrol.Metin(neden, "İptal nedeni", IptalNedeniEnUzun);
        DurumDegistir(KalemDurumu.IptalEdildi);
        IptalNedeni = temizNeden;
    }

    private void DurumDegistir(KalemDurumu hedef)
    {
        if (!IzinVerilenGecisler[Durum].Contains(hedef))
        {
            throw new GecersizIslemIstisnasi(
                $"{this} kalemi \"{Durum.GorunenAd()}\" durumundan \"{hedef.GorunenAd()}\" durumuna geçirilemez.");
        }

        Durum = hedef;
    }
}
