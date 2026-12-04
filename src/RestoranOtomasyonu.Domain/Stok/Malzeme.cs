using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Domain.Stok;

/// <summary>
/// Reçetelerde kullanılan ve stoğu takip edilen hammadde (un, domates, kıyma, ayran vb.).
/// </summary>
/// <remarks>
/// <see cref="MevcutMiktar"/> yalnızca bu sınıfın metotlarıyla, her seferinde bir
/// <see cref="StokHareketi"/> kaydedilerek değişir; dışarıdan atanamaz. Stok hiçbir zaman eksiye düşmez.
/// </remarks>
public class Malzeme : YumusakSilinebilirVarlik
{
    public const int AdEnUzun = 100;

    /// <summary>Miktarlarda izin verilen en fazla ondalık basamak (ör. 0,125 g).</summary>
    public const int MiktarOndalikBasamak = 3;

    private readonly List<StokHareketi> _hareketler = [];

    private Malzeme()
    {
    }

    public Malzeme(string ad, OlcuBirimi birim, decimal kritikSeviye, Tedarikci? tedarikci = null)
    {
        Birim = Kontrol.TanimliDeger(birim, "Ölçü birimi");
        BilgileriGuncelle(ad, kritikSeviye, tedarikci);
    }

    public string Ad { get; private set; } = null!;

    public OlcuBirimi Birim { get; private set; }

    /// <summary>Stokta şu an bulunan miktar (<see cref="Birim"/> cinsinden).</summary>
    public decimal MevcutMiktar { get; private set; }

    /// <summary>Stok bu seviyeye ya da altına indiğinde malzeme kritik stok listesinde gösterilir.</summary>
    public decimal KritikSeviye { get; private set; }

    public int? TedarikciId { get; private set; }

    public Tedarikci? Tedarikci { get; private set; }

    /// <summary>Bu malzemenin stok defteri (yalnızca okunabilir).</summary>
    public IReadOnlyCollection<StokHareketi> Hareketler => _hareketler.AsReadOnly();

    public bool KritikSeviyedeMi => MevcutMiktar <= KritikSeviye;

    public bool YeterliMi(decimal miktar)
    {
        return MevcutMiktar >= miktar;
    }

    public void BilgileriGuncelle(string ad, decimal kritikSeviye, Tedarikci? tedarikci)
    {
        Ad = Kontrol.Metin(ad, "Malzeme adı", AdEnUzun);
        KritikSeviye = Miktar(Kontrol.NegatifOlmayan(kritikSeviye, "Kritik seviye"), "Kritik seviye");
        Tedarikci = tedarikci;
        TedarikciId = tedarikci?.Id;
    }

    /// <summary>Tedarikçiden gelen malı stoğa ekler.</summary>
    public StokHareketi Giris(decimal miktar, DateTime zaman, string? aciklama = null)
    {
        return HareketEkle(StokHareketTuru.Giris, PozitifMiktar(miktar), zaman, aciklama);
    }

    /// <summary>Sipariş reçetesi için stoktan düşer ve hareketi düşüme yol açan kaleme bağlar.</summary>
    /// <exception cref="StokYetersizIstisnasi">Stok yetmiyorsa; bu durumda hiçbir değişiklik yapılmaz.</exception>
    public StokHareketi Tuket(decimal miktar, DateTime zaman, string? aciklama = null, SiparisKalemi? siparisKalemi = null)
    {
        return Cikis(StokHareketTuru.SiparisTuketimi, miktar, zaman, aciklama, siparisKalemi);
    }

    /// <summary>Bozulan ya da kullanılamaz hâle gelen malzemeyi nedeniyle birlikte stoktan düşer.</summary>
    /// <exception cref="StokYetersizIstisnasi">Fire miktarı mevcut stoktan fazlaysa.</exception>
    public StokHareketi FireKaydet(decimal miktar, DateTime zaman, string neden)
    {
        return Cikis(StokHareketTuru.Fire, miktar, zaman, Kontrol.Metin(neden, "Fire nedeni", StokHareketi.AciklamaEnUzun));
    }

    /// <summary>
    /// Sayımda bulunan gerçek miktarı girer; fark kadar bir hareket oluşturur.
    /// Sayım sistemle aynıysa hareket oluşturulmaz ve <c>null</c> döner.
    /// </summary>
    public StokHareketi? SayimSonucuGir(decimal sayilanMiktar, DateTime zaman, string? aciklama = null)
    {
        var sayilan = Miktar(Kontrol.NegatifOlmayan(sayilanMiktar, "Sayılan miktar"), "Sayılan miktar");
        var fark = sayilan - MevcutMiktar;

        return fark == 0 ? null : HareketEkle(StokHareketTuru.SayimFarki, fark, zaman, aciklama);
    }

    public override string ToString()
    {
        return $"{Ad} ({Birim.MiktarYaz(MevcutMiktar)})";
    }

    private StokHareketi Cikis(StokHareketTuru tur, decimal miktar, DateTime zaman, string? aciklama, SiparisKalemi? siparisKalemi = null)
    {
        var dusulecek = PozitifMiktar(miktar);
        if (!YeterliMi(dusulecek))
        {
            throw new StokYetersizIstisnasi(this, dusulecek);
        }

        return HareketEkle(tur, -dusulecek, zaman, aciklama, siparisKalemi);
    }

    private StokHareketi HareketEkle(StokHareketTuru tur, decimal isaretliMiktar, DateTime zaman, string? aciklama, SiparisKalemi? siparisKalemi = null)
    {
        var hareket = new StokHareketi(this, tur, isaretliMiktar, zaman, aciklama, siparisKalemi);
        _hareketler.Add(hareket);
        MevcutMiktar = hareket.SonrakiMiktar;
        return hareket;
    }

    private static decimal PozitifMiktar(decimal miktar)
    {
        return Miktar(Kontrol.Pozitif(miktar, "Miktar"), "Miktar");
    }

    private static decimal Miktar(decimal miktar, string alanAdi)
    {
        return Kontrol.EnFazlaOndalik(miktar, MiktarOndalikBasamak, alanAdi);
    }
}
