using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using RestoranOtomasyonu.AI.Araclar;
using RestoranOtomasyonu.AI.Saglayicilar;
using RestoranOtomasyonu.AI.Sohbet;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.AI.Hizmetler;

/// <summary>Asistanın bir soruya verdiği yanıt.</summary>
/// <param name="YeniMesajlar">Sohbete eklenecek mesajlar (soru, araç çağrıları ve sonuçları, yanıt); sonraki soruda geri verilir.</param>
/// <param name="KullanilanVeriler">Yanıt için okunan veriler (ör. "Satış özeti"); ekranda gösterilir.</param>
public sealed record AsistanYaniti(string Metin, IReadOnlyList<SohbetMesaji> YeniMesajlar, IReadOnlyList<string> KullanilanVeriler, bool KesildiMi);

/// <summary>
/// Yöneticinin doğal dille sorduğu soruları, restoranın verilerini yalnızca okuyan araçlarla yanıtlar. Model bir
/// araç isterse çalıştırılır, sonucu modele verilir; model yanıtını bitirene kadar sürer (en fazla
/// <see cref="EnFazlaAdim"/> tur). Döngü burada, uygulamada çalışır: araçlar yerel veritabanını okur ve iki
/// sağlayıcı da aynı döngüyü kullanır.
/// </summary>
public sealed class YoneticiAsistani(IEnumerable<IAsistanAraci> araclar, IslemBaglami baglam)
{
    /// <summary>Bir soruda modele en fazla bu kadar istek gönderilir; döngü sonsuza gitmesin.</summary>
    public const int EnFazlaAdim = 8;

    internal static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly IReadOnlyList<IAsistanAraci> _araclar = araclar.ToList();

    /// <summary>Ekranda örnek olarak gösterilen sorular.</summary>
    public static IReadOnlyList<string> OrnekSorular { get; } =
    [
        "Bu hafta geçen haftaya göre nasıl gitti?",
        "Son 30 günde en çok ve en az satan ürünler hangileri?",
        "Hangi gün ve saatlerde en yoğunuz?",
        "Kritik seviyedeki malzemeler neler, ne kadar tüketiyoruz?",
        "Şu an salonda durum ne?",
    ];

    /// <param name="gecmis">Sohbetin önceki mesajları (aynı sağlayıcıyla).</param>
    /// <exception cref="YapayZekaIstisnasi">Sağlayıcı yanıt vermezse ya da soru çok fazla adım gerektirirse.</exception>
    public async Task<AsistanYaniti> SorAsync(
        IYapayZekaSaglayici saglayici,
        IReadOnlyList<SohbetMesaji> gecmis,
        string soru,
        CancellationToken iptal = default)
    {
        var yonetici = await baglam.PersonelAsync(Yetki.YapayZekaAsistani, iptal);
        if (string.IsNullOrWhiteSpace(soru))
        {
            throw new GecersizDegerIstisnasi("Soru", "Bir soru yazın.");
        }

        var mesajlar = new List<SohbetMesaji>(gecmis);
        var yeniler = new List<SohbetMesaji> { new KullaniciMesaji(soru.Trim()) };
        mesajlar.AddRange(yeniler);
        var kullanilan = new List<string>();
        var tanimlar = _araclar.Select(a => a.Tanim).ToList();
        var sistem = SistemMetni(yonetici.AdSoyad, baglam.Simdi);

        for (var adim = 0; adim < EnFazlaAdim; adim++)
        {
            var yanit = await saglayici.YanitlaAsync(new ModelIstegi(sistem, mesajlar, tanimlar, null, Ozen.Orta), iptal);
            mesajlar.Add(yanit.Mesaj);
            yeniler.Add(yanit.Mesaj);
            if (yanit.Neden != BitisNedeni.AracBekliyor)
            {
                return new AsistanYaniti(yanit.Mesaj.Metin, yeniler, kullanilan.Distinct().ToList(), yanit.Neden == BitisNedeni.Kesildi);
            }

            var sonuclar = new List<AracSonucu>();
            foreach (var cagri in yanit.Mesaj.AracCagrilari)
            {
                var arac = _araclar.FirstOrDefault(a => a.Tanim.Ad == cagri.Ad);
                if (arac is not null)
                {
                    kullanilan.Add(arac.GorunenAd);
                }

                sonuclar.Add(await CalistirAsync(arac, cagri, iptal));
            }

            var sonucMesaji = new AracSonuclariMesaji(sonuclar);
            mesajlar.Add(sonucMesaji);
            yeniler.Add(sonucMesaji);
        }

        throw new YapayZekaIstisnasi("Soru çok fazla adım gerektirdi. Soruyu daha küçük parçalara bölerek sorun.");
    }

    /// <summary>Aracı çalıştırır. Hatalar modele bildirilir; model düzeltip yeniden deneyebilir ya da kullanıcıya söyler.</summary>
    private static async Task<AracSonucu> CalistirAsync(IAsistanAraci? arac, AracCagrisi cagri, CancellationToken iptal)
    {
        if (arac is null)
        {
            return new AracSonucu(cagri.Id, cagri.Ad, $"'{cagri.Ad}' adında bir araç yok.", HataMi: true);
        }

        try
        {
            var sonuc = await arac.CalistirAsync(cagri.Girdi, iptal);
            return new AracSonucu(cagri.Id, cagri.Ad, JsonSerializer.Serialize(sonuc, JsonAyarlari), HataMi: false);
        }
        catch (Exception hata) when (hata is ArgumentException or (IsKuraliIstisnasi and not OturumGerekliIstisnasi))
        {
            return new AracSonucu(cagri.Id, cagri.Ad, hata.Message, HataMi: true);
        }
    }

    internal static string SistemMetni(string yoneticiAdi, DateTime simdiUtc)
    {
        var simdi = YerelSaat.Cevir(simdiUtc);
        var turkce = CultureInfo.GetCultureInfo("tr-TR");
        return $"""
            Sen Ruh-i Revan adlı Türk mutfağı restoranının yönetim yazılımındaki yapay zeka asistanısın. {yoneticiAdi} adlı yöneticinin sorularını yanıtlıyorsun.

            Bugün {simdi.ToString("d MMMM yyyy dddd", turkce)}, saat {simdi:HH:mm} (Türkiye saati). Haftalar pazartesi başlar.

            Yanıtlarken:
            - Rakamları yalnızca araçlardan gelen verilere dayandır; tahmin etme, uydurma. Gerekirse birden çok araç kullan.
            - Soruda tarih aralığı yoksa makul bir aralık seç ve yanıtta hangi aralığa baktığını söyle.
            - Veride olmayan bir şey sorulursa bunu açıkça söyle.
            - Kayıt değiştiremezsin; değişiklik istenirse bunun hangi ekrandan yapılacağını söyle (Menü, Stok, Personel, Rezervasyonlar, Salon düzeni).
            - Türkçe, kısa ve net yaz; önce sorunun cevabını ver, sonra gerekiyorsa kısa bir yorum ya da öneri ekle.
            - Tutarları ₺1.234,50 biçiminde yaz. Başlık, tablo ya da kalın yazı kullanma; gerekirse satır başında "• " ile madde yaz.
            """;
    }
}
