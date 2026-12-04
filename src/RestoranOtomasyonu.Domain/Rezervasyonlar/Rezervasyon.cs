using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Salon;

namespace RestoranOtomasyonu.Domain.Rezervasyonlar;

/// <summary>
/// Bir müşterinin belirli bir masayı belirli bir zaman aralığı için ayırması.
/// </summary>
/// <remarks>
/// Aynı masada zaman aralığı kesişen iki geçerli rezervasyon olamaz. Kural burada
/// <see cref="CakismaKontrolEt"/> ile denetlenir ve veritabanında EXCLUDE kısıtıyla ayrıca güvenceye alınır;
/// böylece aynı anda kaydedilen iki rezervasyon bile çakışamaz.
/// </remarks>
public class Rezervasyon : DenetlenebilirVarlik
{
    public const int NotEnUzun = 250;
    public const int NedenEnUzun = 250;
    public static readonly TimeSpan EnKisaSure = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan EnUzunSure = TimeSpan.FromHours(6);

    private Rezervasyon()
    {
    }

    /// <param name="simdi">Geçmişe rezervasyon yapılmasını engellemek için şu anki zaman (UTC).</param>
    public Rezervasyon(Musteri musteri, Masa masa, DateTime baslangic, DateTime bitis, int kisiSayisi, DateTime simdi, string? not = null)
    {
        if (musteri.SilindiMi)
        {
            throw new GecersizIslemIstisnasi($"{musteri.AdSoyad} silinmiş bir müşteri; rezervasyon yapılamaz.");
        }

        Musteri = musteri;
        MusteriId = musteri.Id;
        KisiSayisi = Kontrol.Pozitif(kisiSayisi, "Kişi sayısı");
        MasaAta(masa);
        ZamanAta(baslangic, bitis, simdi);
        NotGuncelle(not);
        Durum = RezervasyonDurumu.Onaylandi;
    }

    public int MusteriId { get; private set; }

    public Musteri Musteri { get; private set; } = null!;

    public int MasaId { get; private set; }

    public Masa Masa { get; private set; } = null!;

    public DateTime Baslangic { get; private set; }

    public DateTime Bitis { get; private set; }

    public int KisiSayisi { get; private set; }

    public RezervasyonDurumu Durum { get; private set; }

    public string? Not { get; private set; }

    public string? IptalNedeni { get; private set; }

    /// <summary>
    /// Rezervasyon masayı o zaman aralığında meşgul ediyor mu? Bekleyen ve gelmiş müşteriler eder;
    /// iptal edilen ve gelmeyenlerin zamanı başkasına verilebilir.
    /// </summary>
    public bool MasayiMesgulEderMi => Durum is RezervasyonDurumu.Onaylandi or RezervasyonDurumu.Geldi;

    /// <summary>Verilen zaman aralığı bu rezervasyonla kesişiyor mu? (Bitişe denk gelen başlangıç kesişmez.)</summary>
    public bool CakisiyorMu(DateTime baslangic, DateTime bitis)
    {
        return MasayiMesgulEderMi && baslangic < Bitis && Baslangic < bitis;
    }

    /// <summary>Bu rezervasyonun, aynı masadaki diğer rezervasyonlardan biriyle çakışmadığını doğrular.</summary>
    /// <exception cref="RezervasyonCakismasiIstisnasi">Çakışan bir rezervasyon varsa.</exception>
    public void CakismaKontrolEt(IEnumerable<Rezervasyon> digerRezervasyonlar)
    {
        var cakisan = digerRezervasyonlar.FirstOrDefault(r =>
            !r.AyniKayitMi(this) && r.Masa.AyniKayitMi(Masa) && r.CakisiyorMu(Baslangic, Bitis));

        if (cakisan is not null)
        {
            throw new RezervasyonCakismasiIstisnasi(cakisan);
        }
    }

    public void ZamanDegistir(DateTime baslangic, DateTime bitis, DateTime simdi)
    {
        OnayliOlmali("zamanı değiştirilemez");
        ZamanAta(baslangic, bitis, simdi);
    }

    public void MasaDegistir(Masa masa)
    {
        OnayliOlmali("masası değiştirilemez");
        MasaAta(masa);
    }

    public void KisiSayisiniDegistir(int kisiSayisi)
    {
        OnayliOlmali("kişi sayısı değiştirilemez");
        var yeni = Kontrol.Pozitif(kisiSayisi, "Kişi sayısı");
        KapasiteKontrol(Masa, yeni);
        KisiSayisi = yeni;
    }

    public void NotGuncelle(string? not)
    {
        Not = Kontrol.IstegeBagliMetin(not, "Not", NotEnUzun);
    }

    public void MusteriGeldi()
    {
        OnayliOlmali("geldi olarak işaretlenemez");
        Durum = RezervasyonDurumu.Geldi;
    }

    /// <exception cref="GecersizIslemIstisnasi">Rezervasyon saati henüz gelmemişse.</exception>
    public void GelmediOlarakIsaretle(DateTime simdi)
    {
        OnayliOlmali("gelmedi olarak işaretlenemez");
        if (Kontrol.Utc(simdi, "Şu anki zaman") < Baslangic)
        {
            throw new GecersizIslemIstisnasi("Rezervasyon saati gelmeden müşteri gelmedi olarak işaretlenemez.");
        }

        Durum = RezervasyonDurumu.Gelmedi;
    }

    public void IptalEt(string neden)
    {
        OnayliOlmali("iptal edilemez");
        IptalNedeni = Kontrol.Metin(neden, "İptal nedeni", NedenEnUzun);
        Durum = RezervasyonDurumu.IptalEdildi;
    }

    public override string ToString()
    {
        return $"{Musteri.AdSoyad} – {Masa}, {YerelSaat.AralikYaz(Baslangic, Bitis)}";
    }

    private void MasaAta(Masa masa)
    {
        if (masa.SilindiMi)
        {
            throw new GecersizIslemIstisnasi($"{masa} kullanımdan kaldırılmış.");
        }

        KapasiteKontrol(masa, KisiSayisi);
        Masa = masa;
        MasaId = masa.Id;
    }

    private void ZamanAta(DateTime baslangic, DateTime bitis, DateTime simdi)
    {
        Kontrol.Utc(baslangic, "Başlangıç");
        Kontrol.Utc(bitis, "Bitiş");
        if (baslangic <= Kontrol.Utc(simdi, "Şu anki zaman"))
        {
            throw new GecersizDegerIstisnasi("Başlangıç", "Geçmiş bir zamana rezervasyon yapılamaz.");
        }

        var sure = bitis - baslangic;
        if (sure < EnKisaSure || sure > EnUzunSure)
        {
            throw new GecersizDegerIstisnasi(
                "Bitiş",
                $"Rezervasyon süresi en az {EnKisaSure.TotalMinutes:0} dakika, en fazla {EnUzunSure.TotalHours:0} saat olmalıdır.");
        }

        Baslangic = baslangic;
        Bitis = bitis;
    }

    private static void KapasiteKontrol(Masa masa, int kisiSayisi)
    {
        if (kisiSayisi > masa.Kapasite)
        {
            throw new GecersizDegerIstisnasi("Kişi sayısı", $"{masa} en fazla {masa.Kapasite} kişiliktir.");
        }
    }

    private void OnayliOlmali(string islem)
    {
        if (Durum != RezervasyonDurumu.Onaylandi)
        {
            throw new GecersizIslemIstisnasi($"Rezervasyon \"{Durum.GorunenAd()}\" durumunda; {islem}.");
        }
    }
}
