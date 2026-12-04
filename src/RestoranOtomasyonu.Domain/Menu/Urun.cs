using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Domain.Menu;

/// <summary>
/// Menüde satılan ürün. Fiyatını, alerjenlerini ve reçetesini kendisi yönetir:
/// fiyat değiştiğinde geçmiş kaydı tutulur, reçetede aynı malzeme iki kez bulunamaz.
/// </summary>
public class Urun : YumusakSilinebilirVarlik
{
    public const int AdEnUzun = 100;
    public const int AciklamaEnUzun = 500;
    public const int EnUzunHazirlamaSuresi = 240;

    private readonly List<Alerjen> _alerjenler = [];
    private readonly List<ReceteKalemi> _receteKalemleri = [];
    private readonly List<UrunFiyatGecmisi> _fiyatGecmisi = [];

    private Urun()
    {
    }

    public Urun(string ad, Kategori kategori, Para fiyat, int hazirlamaSuresiDakika, string? aciklama = null)
    {
        BilgileriGuncelle(ad, kategori, hazirlamaSuresiDakika, aciklama);
        Fiyat = FiyatKontrol(fiyat);
        SatistaMi = true;
    }

    public string Ad { get; private set; } = null!;

    public string? Aciklama { get; private set; }

    public int KategoriId { get; private set; }

    public Kategori Kategori { get; private set; } = null!;

    /// <summary>Güncel satış fiyatı. Siparişe eklenirken bu fiyatın o anki kopyası alınır.</summary>
    public Para Fiyat { get; private set; }

    /// <summary>Ortalama hazırlanma süresi; mutfak ekranında gecikmeleri işaretlemek için kullanılır.</summary>
    public int HazirlamaSuresiDakika { get; private set; }

    /// <summary>Satışta olmayan ürün menüde görünür ama siparişe eklenemez (ör. günün çorbası bitti).</summary>
    public bool SatistaMi { get; private set; }

    public IReadOnlyCollection<Alerjen> Alerjenler => _alerjenler.AsReadOnly();

    public IReadOnlyCollection<ReceteKalemi> ReceteKalemleri => _receteKalemleri.AsReadOnly();

    public IReadOnlyCollection<UrunFiyatGecmisi> FiyatGecmisi => _fiyatGecmisi.AsReadOnly();

    /// <summary>Ürün şu an siparişe eklenebilir mi?</summary>
    public bool SiparisVerilebilirMi => SatistaMi && !SilindiMi;

    public void BilgileriGuncelle(string ad, Kategori kategori, int hazirlamaSuresiDakika, string? aciklama)
    {
        Ad = Kontrol.Metin(ad, "Ürün adı", AdEnUzun);
        Aciklama = Kontrol.IstegeBagliMetin(aciklama, "Açıklama", AciklamaEnUzun);
        HazirlamaSuresiDakika = Kontrol.Aralikta(hazirlamaSuresiDakika, 1, EnUzunHazirlamaSuresi, "Hazırlama süresi (dk)");
        Kategori = kategori;
        KategoriId = kategori.Id;
    }

    /// <summary>
    /// Fiyatı değiştirir ve eski/yeni fiyatı geçmişe kaydeder. Yeni fiyat eskisiyle aynıysa hiçbir şey yapmaz.
    /// Daha önce alınmış siparişler etkilenmez, çünkü onlar kendi fiyat kopyalarını taşır.
    /// </summary>
    /// <returns>Oluşan geçmiş kaydı; fiyat değişmediyse <c>null</c>.</returns>
    public UrunFiyatGecmisi? FiyatDegistir(Para yeniFiyat, DateTime zaman)
    {
        FiyatKontrol(yeniFiyat);
        if (yeniFiyat == Fiyat)
        {
            return null;
        }

        var kayit = new UrunFiyatGecmisi(Fiyat, yeniFiyat, zaman);
        _fiyatGecmisi.Add(kayit);
        Fiyat = yeniFiyat;
        return kayit;
    }

    public void SatisaAc()
    {
        if (SatistaMi)
        {
            throw new GecersizIslemIstisnasi($"{Ad} zaten satışta.");
        }

        SatistaMi = true;
    }

    public void SatistanKaldir()
    {
        if (!SatistaMi)
        {
            throw new GecersizIslemIstisnasi($"{Ad} zaten satışta değil.");
        }

        SatistaMi = false;
    }

    /// <summary>Alerjeni ekler; zaten ekliyse bir şey yapmaz.</summary>
    public void AlerjenEkle(Alerjen alerjen)
    {
        if (!_alerjenler.Any(a => a.AyniKayitMi(alerjen)))
        {
            _alerjenler.Add(alerjen);
        }
    }

    public void AlerjenCikar(Alerjen alerjen)
    {
        _alerjenler.RemoveAll(a => a.AyniKayitMi(alerjen));
    }

    /// <summary>Ürünün, verilen alerjenlerden en az birini içerip içermediğini söyler.</summary>
    public bool AlerjenIceriyorMu(IEnumerable<int> alerjenIdleri)
    {
        var aranan = alerjenIdleri.ToHashSet();
        return _alerjenler.Any(a => aranan.Contains(a.Id));
    }

    /// <summary>Malzemeyi reçeteye ekler; malzeme zaten reçetedeyse miktarını günceller.</summary>
    public ReceteKalemi ReceteyeEkleVeyaGuncelle(Malzeme malzeme, decimal porsiyonMiktari)
    {
        var mevcut = _receteKalemleri.Find(k => k.Malzeme.AyniKayitMi(malzeme));
        if (mevcut is not null)
        {
            mevcut.MiktarDegistir(porsiyonMiktari);
            return mevcut;
        }

        var kalem = new ReceteKalemi(malzeme, porsiyonMiktari);
        _receteKalemleri.Add(kalem);
        return kalem;
    }

    /// <exception cref="GecersizIslemIstisnasi">Malzeme reçetede yoksa.</exception>
    public void RecetedenCikar(Malzeme malzeme)
    {
        if (_receteKalemleri.RemoveAll(k => k.Malzeme.AyniKayitMi(malzeme)) == 0)
        {
            throw new GecersizIslemIstisnasi($"{malzeme.Ad}, {Ad} reçetesinde bulunmuyor.");
        }
    }

    /// <summary>
    /// Verilen adet için gereken toplam malzeme miktarlarını hesaplar (ör. 2 Adana → 360 g kıyma).
    /// Sipariş mutfağa gönderilirken stok düşümü için kullanılır.
    /// </summary>
    public IReadOnlyDictionary<Malzeme, decimal> MalzemeIhtiyaci(int adet)
    {
        Kontrol.Pozitif(adet, "Adet");
        return _receteKalemleri.ToDictionary(k => k.Malzeme, k => k.Miktar * adet);
    }

    public override string ToString()
    {
        return $"{Ad} ({Fiyat})";
    }

    private static Para FiyatKontrol(Para fiyat)
    {
        if (fiyat.SifirMi)
        {
            throw new GecersizDegerIstisnasi("Fiyat", "Ürün fiyatı sıfırdan büyük olmalıdır.");
        }

        return fiyat;
    }
}
