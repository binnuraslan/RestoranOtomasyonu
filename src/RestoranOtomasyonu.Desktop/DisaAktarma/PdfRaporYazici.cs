using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RestoranOtomasyonu.Business.Raporlar;

namespace RestoranOtomasyonu.Desktop.DisaAktarma;

/// <summary>
/// Raporu yazdırılabilir A4 PDF'e yazar: restoran başlığı, gösterge kutuları ve her bölüm için bir tablo.
/// Her sayfanın altında sayfa numarası vardır.
/// </summary>
public sealed class PdfRaporYazici : IRaporYazici
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    private const string Bordo = "#6E2328";
    private const string Zeytin = "#45482C";
    private const string Krem = "#F6F1E7";
    private const string Kenar = "#E3D9C7";
    private const string Ikincil = "#5F5A4C";

    /// <summary>PDF'te listelenen en çok satan ürün sayısı; tamamı Excel çıktısındadır.</summary>
    public const int UrunSayisi = 20;

    static PdfRaporYazici()
    {
        // QuestPDF Community lisansı: bireysel kullanım ve yıllık geliri 1 milyon doları aşmayan işletmeler için ücretsiz.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public string BicimAdi => "PDF";

    public string Uzanti => "pdf";

    public void Yaz(RaporIcerigi rapor, Stream hedef)
    {
        Document.Create(belge => belge.Page(sayfa =>
        {
            sayfa.Size(PageSizes.A4);
            sayfa.Margin(1.5f, Unit.Centimetre);
            sayfa.DefaultTextStyle(s => s.FontSize(9.5f).FontColor("#2E2F1C"));

            sayfa.Header().Element(b => UstBilgi(b, rapor));
            sayfa.Content().PaddingVertical(10).Column(sutun =>
            {
                sutun.Spacing(14);
                sutun.Item().Element(b => Gostergeler(b, rapor.Satis));
                sutun.Item().Element(b => GunlukSatis(b, rapor.Satis));
                sutun.Item().Element(b => Urunler(b, rapor.Urunler));
                sutun.Item().Element(b => Personel(b, rapor.Personel));
                sutun.Item().Element(b => Yogunluk(b, rapor.Yogunluk));
                sutun.Item().Element(b => Stok(b, rapor.Stok));
            });
            sayfa.Footer().AlignRight().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(8).FontColor(Ikincil));
                t.Span($"{rapor.RestoranAdi} · {rapor.AralikMetni} · Sayfa ");
                t.CurrentPageNumber();
                t.Span(" / ");
                t.TotalPages();
            });
        })).GeneratePdf(hedef);
    }

    private static void UstBilgi(IContainer kap, RaporIcerigi rapor)
    {
        kap.BorderBottom(2).BorderColor(Bordo).PaddingBottom(6).Row(satir =>
        {
            satir.RelativeItem().Column(c =>
            {
                c.Item().Text(rapor.RestoranAdi).FontSize(20).SemiBold().FontColor(Bordo);
                c.Item().Text($"Rapor · {rapor.AralikMetni}").FontSize(12).SemiBold();
            });
            satir.AutoItem().AlignBottom().AlignRight().Text($"Oluşturan: {rapor.Olusturan}\n{rapor.Olusturma.ToString("dd.MM.yyyy HH:mm", Turkce)}")
                .FontSize(8.5f).FontColor(Ikincil);
        });
    }

    private static void Gostergeler(IContainer kap, SatisOzeti s)
    {
        (string Baslik, string Deger, string Ayrinti)[] kutular =
        [
            ("Ciro", s.Ciro.ToString(), $"{s.SiparisSayisi} hesap"),
            ("Ortalama adisyon", s.OrtalamaAdisyon.ToString(), $"Kişi başı {s.KisiBasi}"),
            ("Misafir", s.KisiSayisi.ToString("N0", Turkce), string.Empty),
            ("Nakit / kart", $"{s.Nakit} / {s.Kart}", string.Empty),
            ("İndirim", s.IndirimToplami.ToString(), $"{s.IndirimliSiparisSayisi} hesapta"),
            ("İptal", s.IptalTutari.ToString(), $"{s.IptalKalemSayisi} kalem · {s.IptalSiparisSayisi} sipariş"),
        ];
        kap.Column(c =>
        {
            c.Item().Element(BolumBasligi).Text("Satış özeti");
            c.Item().Table(t =>
            {
                t.ColumnsDefinition(d =>
                {
                    d.RelativeColumn();
                    d.RelativeColumn();
                    d.RelativeColumn();
                });
                foreach (var (baslik, deger, ayrinti) in kutular)
                {
                    t.Cell().Padding(3).Background(Krem).Border(0.5f).BorderColor(Kenar).Padding(8).Column(k =>
                    {
                        k.Item().Text(baslik).FontSize(8).FontColor(Ikincil);
                        k.Item().Text(deger).FontSize(12).SemiBold();
                        if (ayrinti.Length > 0)
                        {
                            k.Item().Text(ayrinti).FontSize(7.5f).FontColor(Ikincil);
                        }
                    });
                }
            });
        });
    }

    private static void GunlukSatis(IContainer kap, SatisOzeti s)
    {
        Tablo(kap, "Günlük satış", ["Gün", "Hesap", "Ciro", "Ortalama", "Nakit", "Kart", "İndirim"], [2.2f, 1, 1.6f, 1.4f, 1.5f, 1.5f, 1.2f],
            s.Gunler.Select(g => new[]
            {
                g.Gun.ToString("dd.MM.yyyy ddd", Turkce), g.SiparisSayisi.ToString(Turkce), g.Ciro.ToString(), g.OrtalamaAdisyon.ToString(),
                g.Nakit.ToString(), g.Kart.ToString(), g.Indirim.ToString(),
            }),
            ["Toplam", s.SiparisSayisi.ToString(Turkce), s.Ciro.ToString(), s.OrtalamaAdisyon.ToString(), s.Nakit.ToString(), s.Kart.ToString(), s.IndirimToplami.ToString()]);
    }

    private static void Urunler(IContainer kap, UrunRaporu r)
    {
        kap.Column(c =>
        {
            c.Item().Element(b => Tablo(b, $"En çok satan {Math.Min(UrunSayisi, r.Urunler.Count)} ürün (indirim öncesi tutar)",
                ["Ürün", "Kategori", "Adet", "Tutar", "Pay"], [2.4f, 2, 1, 1.6f, 0.9f],
                r.Urunler.Take(UrunSayisi).Select(u => new[] { u.UrunAdi, u.KategoriAdi, u.Adet.ToString(Turkce), u.Tutar.ToString(), $"%{u.Pay.ToString("0.#", Turkce)}" }),
                null,
                metinSutunu: 2));
            c.Item().PaddingTop(10).Element(b => Tablo(b, "Kategoriler", ["Kategori", "Adet", "Tutar", "Pay"], [3, 1, 1.6f, 0.9f],
                r.Kategoriler.Select(k => new[] { k.KategoriAdi, k.Adet.ToString(Turkce), k.Tutar.ToString(), $"%{k.Pay.ToString("0.#", Turkce)}" }),
                ["Toplam", r.Kategoriler.Sum(k => k.Adet).ToString(Turkce), r.ToplamTutar.ToString(), "%100"]));
        });
    }

    private static void Personel(IContainer kap, IReadOnlyList<PersonelPerformansi> liste)
    {
        Tablo(kap, "Personel performansı (masayı açan garsona göre)",
            ["Garson", "Hesap", "Ciro", "Ortalama", "Misafir", "İndirim", "İptal kalem", "İptal sipariş"], [2.2f, 1, 1.7f, 1.4f, 1, 1.4f, 1, 1],
            liste.Select(p => new[]
            {
                p.GarsonAdi, p.SiparisSayisi.ToString(Turkce), p.Ciro.ToString(), p.OrtalamaAdisyon.ToString(), p.KisiSayisi.ToString(Turkce),
                p.IndirimToplami.ToString(), p.IptalKalemSayisi.ToString(Turkce), p.IptalSiparisSayisi.ToString(Turkce),
            }),
            null);
    }

    /// <summary>Gün × saat tablosu; hücrenin rengi, en yoğun saate oranla koyulaşır.</summary>
    private static void Yogunluk(IContainer kap, YogunlukRaporu r)
    {
        kap.ShowEntire().Column(c =>
        {
            c.Item().Element(BolumBasligi).Text("Masa açılışları (haftanın günü × saat)");
            if (r.Saatler.Count == 0)
            {
                c.Item().Text("Seçilen günlerde masa açılmadı.").FontColor(Ikincil);
                return;
            }

            c.Item().Table(t =>
            {
                t.ColumnsDefinition(d =>
                {
                    d.ConstantColumn(62);
                    foreach (var _ in r.Saatler)
                    {
                        d.RelativeColumn();
                    }
                });
                t.Cell();
                foreach (var saat in r.Saatler)
                {
                    t.Cell().AlignCenter().Text($"{saat:00}").FontSize(8).FontColor(Ikincil);
                }

                for (var gun = 0; gun < 7; gun++)
                {
                    t.Cell().PaddingVertical(2).Text(YogunlukRaporu.GunAdlari[gun]).FontSize(8.5f);
                    for (var i = 0; i < r.Saatler.Count; i++)
                    {
                        var sayi = r.Sayilar[gun, i];
                        var oran = r.EnYogun == 0 ? 0 : (double)sayi / r.EnYogun;
                        var renk = sayi == 0 ? "#FFFFFF" : $"#{(int)(25 + oran * 230):X2}6E2328";
                        t.Cell().Padding(1).Background(renk).Border(0.5f).BorderColor(Kenar).PaddingVertical(3).AlignCenter()
                            .Text(sayi == 0 ? string.Empty : sayi.ToString(Turkce)).FontSize(8)
                            .FontColor(oran > 0.5 ? Colors.White : "#2E2F1C");
                    }
                }
            });
        });
    }

    private static void Stok(IContainer kap, IReadOnlyList<StokRaporSatiri> liste)
    {
        Tablo(kap, "Stok hareketleri (kritik malzemeler bordo)",
            ["Malzeme", "Giriş", "Tüketim", "Fire", "Sayım farkı", "Şu an", "Kritik seviye"], [2.4f, 1.3f, 1.3f, 1, 1.2f, 1.2f, 1.2f],
            liste.Select(m => new[] { m.MalzemeAdi, m.GirisMetni, m.TuketimMetni, m.FireMetni, m.SayimFarkiMetni, m.MevcutMetni, m.KritikSeviyeMetni }),
            null,
            vurgulu: liste.Select(m => m.KritikMi).ToList());
    }

    // ---- Ortak tablo

    private static IContainer BolumBasligi(IContainer kap) =>
        kap.PaddingBottom(4).DefaultTextStyle(s => s.FontSize(11.5f).SemiBold().FontColor(Zeytin));

    /// <summary>
    /// Başlıklı, çizgili tablo. Başlık satırı her sayfada yinelenir; baştaki <paramref name="metinSutunu"/> kadar
    /// sütun (ad, kategori) sola, sayı sütunları sağa yaslıdır.
    /// </summary>
    private static void Tablo(
        IContainer kap,
        string baslik,
        string[] sutunlar,
        float[] genislikler,
        IEnumerable<string[]> satirlar,
        string[]? toplam,
        IReadOnlyList<bool>? vurgulu = null,
        int metinSutunu = 1)
    {
        kap.Column(c =>
        {
            c.Item().Element(BolumBasligi).Text(baslik);
            c.Item().Table(t =>
            {
                t.ColumnsDefinition(d =>
                {
                    foreach (var g in genislikler)
                    {
                        d.RelativeColumn(g);
                    }
                });
                t.Header(h =>
                {
                    for (var i = 0; i < sutunlar.Length; i++)
                    {
                        var hucre = h.Cell().Background(Bordo).PaddingVertical(4).PaddingHorizontal(5);
                        (i < metinSutunu ? hucre.AlignLeft() : hucre.AlignRight()).Text(sutunlar[i]).FontColor(Colors.White).SemiBold().FontSize(8.5f);
                    }
                });

                var sira = 0;
                foreach (var satir in satirlar)
                {
                    var arka = sira % 2 == 1 ? Krem : "#FFFFFF";
                    var bordoMu = vurgulu is not null && sira < vurgulu.Count && vurgulu[sira];
                    for (var i = 0; i < satir.Length; i++)
                    {
                        var hucre = t.Cell().Background(arka).BorderBottom(0.5f).BorderColor(Kenar).PaddingVertical(3).PaddingHorizontal(5);
                        var metin = (i < metinSutunu ? hucre.AlignLeft() : hucre.AlignRight()).Text(satir[i]);
                        if (bordoMu)
                        {
                            metin.FontColor(Bordo).SemiBold();
                        }
                    }

                    sira++;
                }

                if (toplam is not null)
                {
                    for (var i = 0; i < toplam.Length; i++)
                    {
                        var hucre = t.Cell().BorderTop(1).BorderColor(Zeytin).PaddingVertical(4).PaddingHorizontal(5);
                        (i < metinSutunu ? hucre.AlignLeft() : hucre.AlignRight()).Text(toplam[i]).SemiBold();
                    }
                }
            });
        });
    }
}
