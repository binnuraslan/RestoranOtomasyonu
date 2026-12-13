using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Business.Raporlar;

/// <summary>Satış özeti: seçilen günlerde kapanan hesapların ciro, ödeme, indirim ve iptal bilgileri.</summary>
/// <param name="Ciro">Kapanan siparişlerin indirimli toplamı (alınan ödemelere eşittir).</param>
/// <param name="IptalTutari">Mutfağa gönderildikten sonra iptal edilen kalemlerin tutarı (tamamı iptal edilen siparişler dahil).</param>
public sealed record SatisOzeti(
    Para Ciro,
    int SiparisSayisi,
    Para OrtalamaAdisyon,
    int KisiSayisi,
    Para KisiBasi,
    Para Nakit,
    Para Kart,
    Para IndirimToplami,
    int IndirimliSiparisSayisi,
    int IptalSiparisSayisi,
    int IptalKalemSayisi,
    Para IptalTutari,
    IReadOnlyList<GunlukSatis> Gunler);

/// <summary>Satış özetinin bir günü; satış olmayan günler de sıfırla yer alır.</summary>
public sealed record GunlukSatis(DateOnly Gun, int SiparisSayisi, Para Ciro, Para OrtalamaAdisyon, Para Nakit, Para Kart, Para Indirim);

/// <param name="Pay">Ürünün, seçilen günlerdeki ürün satış tutarı içindeki yüzdesi.</param>
public sealed record UrunSatisi(int UrunId, string UrunAdi, string KategoriAdi, int Adet, Para Tutar, decimal Pay);

public sealed record KategoriSatisi(string KategoriAdi, int Adet, Para Tutar, decimal Pay);

/// <summary>Ürün ve kategori satışları. Tutarlar indirim öncesidir (indirim siparişin tamamına uygulanır).</summary>
/// <param name="AzSatanlar">Satıştaki ürünlerden en az satanlar; hiç satmayanlar 0 adetle en üstte.</param>
public sealed record UrunRaporu(
    IReadOnlyList<UrunSatisi> Urunler,
    IReadOnlyList<KategoriSatisi> Kategoriler,
    IReadOnlyList<UrunSatisi> AzSatanlar,
    Para ToplamTutar);

/// <summary>Bir garsonun seçilen günlerdeki performansı (masayı açan garsona yazılır).</summary>
public sealed record PersonelPerformansi(
    int GarsonId,
    string GarsonAdi,
    int SiparisSayisi,
    Para Ciro,
    Para OrtalamaAdisyon,
    int KisiSayisi,
    int IndirimliSiparisSayisi,
    Para IndirimToplami,
    int IptalKalemSayisi,
    int IptalSiparisSayisi);

/// <summary>Haftanın günü × saat yoğunluğu: o gün ve saatte açılan masa sayısı.</summary>
/// <param name="Saatler">Tabloda gösterilen saatler (ilk ve son masa açılışı arasındaki tüm saatler).</param>
/// <param name="Sayilar">[hafta günü (0 = pazartesi), saat sırası] → açılan masa sayısı.</param>
public sealed record YogunlukRaporu(IReadOnlyList<int> Saatler, int[,] Sayilar, int EnYogun)
{
    public static readonly IReadOnlyList<string> GunAdlari = ["Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar"];
}

/// <summary>Bir malzemenin seçilen günlerdeki stok hareketleri ve şu anki durumu.</summary>
public sealed record StokRaporSatiri(
    int MalzemeId,
    string MalzemeAdi,
    OlcuBirimi Birim,
    decimal Giris,
    decimal Tuketim,
    decimal Fire,
    decimal SayimFarki,
    decimal Mevcut,
    decimal KritikSeviye,
    bool KritikMi)
{
    public string GirisMetni => Birim.MiktarYaz(Giris);

    public string TuketimMetni => Birim.MiktarYaz(Tuketim);

    public string FireMetni => Birim.MiktarYaz(Fire);

    public string SayimFarkiMetni => SayimFarki == 0 ? "—" : (SayimFarki > 0 ? "+" : "−") + Birim.MiktarYaz(Math.Abs(SayimFarki));

    public string MevcutMetni => Birim.MiktarYaz(Mevcut);

    public string KritikSeviyeMetni => Birim.MiktarYaz(KritikSeviye);
}
