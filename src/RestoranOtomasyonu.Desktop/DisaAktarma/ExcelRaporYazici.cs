using ClosedXML.Excel;
using RestoranOtomasyonu.Business.Raporlar;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Desktop.DisaAktarma;

/// <summary>
/// Raporu Excel çalışma kitabına yazar: her bölüm ayrı bir sayfa. Tutarlar ve adetler sayı olarak yazılır;
/// böylece Excel'de toplanabilir, süzülebilir ve grafiğe dönüştürülebilir.
/// </summary>
public sealed class ExcelRaporYazici : IRaporYazici
{
    private const string TutarBicimi = "#,##0.00 \"₺\"";
    private const string YuzdeBicimi = "0.0\" %\"";
    private static readonly XLColor Bordo = XLColor.FromHtml("#6E2328");
    private static readonly XLColor Krem = XLColor.FromHtml("#F6F1E7");

    public string BicimAdi => "Excel";

    public string Uzanti => "xlsx";

    public void Yaz(RaporIcerigi rapor, Stream hedef)
    {
        using var kitap = new XLWorkbook();
        kitap.Author = rapor.Olusturan;
        OzetSayfasi(kitap, rapor);
        GunlukSayfa(kitap, rapor.Satis);
        UrunSayfasi(kitap, rapor.Urunler);
        KategoriSayfasi(kitap, rapor.Urunler);
        PersonelSayfasi(kitap, rapor.Personel);
        YogunlukSayfasi(kitap, rapor.Yogunluk);
        StokSayfasi(kitap, rapor.Stok);
        kitap.SaveAs(hedef);
    }

    private static void OzetSayfasi(XLWorkbook kitap, RaporIcerigi rapor)
    {
        var sayfa = kitap.Worksheets.Add("Özet");
        sayfa.Cell(1, 1).Value = $"{rapor.RestoranAdi} · Rapor";
        sayfa.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(16).Font.SetFontColor(Bordo);
        sayfa.Cell(2, 1).Value = rapor.AralikMetni;
        sayfa.Cell(3, 1).Value = $"Oluşturan: {rapor.Olusturan} · {rapor.Olusturma:dd.MM.yyyy HH:mm}";
        sayfa.Range(2, 1, 3, 1).Style.Font.SetFontColor(XLColor.Gray);

        var s = rapor.Satis;
        (string Ad, object Deger, string? Bicim)[] satirlar =
        [
            ("Ciro", s.Ciro.Tutar, TutarBicimi),
            ("Kapanan hesap", s.SiparisSayisi, null),
            ("Ortalama adisyon", s.OrtalamaAdisyon.Tutar, TutarBicimi),
            ("Misafir", s.KisiSayisi, null),
            ("Kişi başı", s.KisiBasi.Tutar, TutarBicimi),
            ("Nakit", s.Nakit.Tutar, TutarBicimi),
            ("Kart", s.Kart.Tutar, TutarBicimi),
            ("İndirim", s.IndirimToplami.Tutar, TutarBicimi),
            ("İndirimli hesap", s.IndirimliSiparisSayisi, null),
            ("İptal tutarı", s.IptalTutari.Tutar, TutarBicimi),
            ("İptal edilen kalem", s.IptalKalemSayisi, null),
            ("İptal edilen sipariş", s.IptalSiparisSayisi, null),
        ];
        Baslik(sayfa, 5, "Gösterge", "Değer");
        for (var i = 0; i < satirlar.Length; i++)
        {
            sayfa.Cell(6 + i, 1).Value = satirlar[i].Ad;
            var hucre = sayfa.Cell(6 + i, 2);
            hucre.Value = XLCellValue.FromObject(satirlar[i].Deger);
            if (satirlar[i].Bicim is { } bicim)
            {
                hucre.Style.NumberFormat.Format = bicim;
            }
        }

        sayfa.Column(1).Width = 26;
        sayfa.Column(2).Width = 20;
    }

    private static void GunlukSayfa(XLWorkbook kitap, SatisOzeti satis)
    {
        var sayfa = kitap.Worksheets.Add("Günlük satış");
        Baslik(sayfa, 1, "Gün", "Hesap", "Ciro", "Ortalama adisyon", "Nakit", "Kart", "İndirim");
        var satir = 2;
        foreach (var g in satis.Gunler)
        {
            sayfa.Cell(satir, 1).Value = g.Gun.ToDateTime(TimeOnly.MinValue);
            sayfa.Cell(satir, 1).Style.DateFormat.Format = "dd.MM.yyyy ddd";
            sayfa.Cell(satir, 2).Value = g.SiparisSayisi;
            Tutarlar(sayfa, satir, 3, g.Ciro, g.OrtalamaAdisyon, g.Nakit, g.Kart, g.Indirim);
            satir++;
        }

        ToplamSatiri(sayfa, satir, 2, satis.SiparisSayisi);
        Tutarlar(sayfa, satir, 3, satis.Ciro, satis.OrtalamaAdisyon, satis.Nakit, satis.Kart, satis.IndirimToplami);
        Bitir(sayfa, satir - 1, 7);
    }

    private static void UrunSayfasi(XLWorkbook kitap, UrunRaporu rapor)
    {
        var sayfa = kitap.Worksheets.Add("Ürünler");
        Baslik(sayfa, 1, "Ürün", "Kategori", "Adet", "Tutar (indirim öncesi)", "Pay");
        var satir = 2;
        foreach (var u in rapor.Urunler)
        {
            sayfa.Cell(satir, 1).Value = u.UrunAdi;
            sayfa.Cell(satir, 2).Value = u.KategoriAdi;
            sayfa.Cell(satir, 3).Value = u.Adet;
            Tutarlar(sayfa, satir, 4, u.Tutar);
            Yuzde(sayfa.Cell(satir, 5), u.Pay);
            satir++;
        }

        ToplamSatiri(sayfa, satir, 3, rapor.Urunler.Sum(u => u.Adet));
        Tutarlar(sayfa, satir, 4, rapor.ToplamTutar);
        Bitir(sayfa, satir - 1, 5);
    }

    private static void KategoriSayfasi(XLWorkbook kitap, UrunRaporu rapor)
    {
        var sayfa = kitap.Worksheets.Add("Kategoriler");
        Baslik(sayfa, 1, "Kategori", "Adet", "Tutar (indirim öncesi)", "Pay");
        var satir = 2;
        foreach (var k in rapor.Kategoriler)
        {
            sayfa.Cell(satir, 1).Value = k.KategoriAdi;
            sayfa.Cell(satir, 2).Value = k.Adet;
            Tutarlar(sayfa, satir, 3, k.Tutar);
            Yuzde(sayfa.Cell(satir, 4), k.Pay);
            satir++;
        }

        Bitir(sayfa, satir - 1, 4);
    }

    private static void PersonelSayfasi(XLWorkbook kitap, IReadOnlyList<PersonelPerformansi> personel)
    {
        var sayfa = kitap.Worksheets.Add("Personel");
        Baslik(sayfa, 1, "Garson", "Hesap", "Ciro", "Ortalama adisyon", "Misafir", "İndirimli hesap", "İndirim", "İptal kalem", "İptal sipariş");
        var satir = 2;
        foreach (var p in personel)
        {
            sayfa.Cell(satir, 1).Value = p.GarsonAdi;
            sayfa.Cell(satir, 2).Value = p.SiparisSayisi;
            Tutarlar(sayfa, satir, 3, p.Ciro, p.OrtalamaAdisyon);
            sayfa.Cell(satir, 5).Value = p.KisiSayisi;
            sayfa.Cell(satir, 6).Value = p.IndirimliSiparisSayisi;
            Tutarlar(sayfa, satir, 7, p.IndirimToplami);
            sayfa.Cell(satir, 8).Value = p.IptalKalemSayisi;
            sayfa.Cell(satir, 9).Value = p.IptalSiparisSayisi;
            satir++;
        }

        Bitir(sayfa, satir - 1, 9);
    }

    /// <summary>Gün × saat tablosu; hücreler, renk ölçeğiyle krem'den bordoya koyulaşır.</summary>
    private static void YogunlukSayfasi(XLWorkbook kitap, YogunlukRaporu rapor)
    {
        var sayfa = kitap.Worksheets.Add("Yoğunluk");
        sayfa.Cell(1, 1).Value = "Masa açılışları (gün × saat)";
        sayfa.Cell(1, 1).Style.Font.SetBold();
        Baslik(sayfa, 2, ["Gün", .. rapor.Saatler.Select(s => $"{s:00}:00")]);
        for (var gun = 0; gun < 7; gun++)
        {
            sayfa.Cell(3 + gun, 1).Value = YogunlukRaporu.GunAdlari[gun];
            for (var i = 0; i < rapor.Saatler.Count; i++)
            {
                sayfa.Cell(3 + gun, 2 + i).Value = rapor.Sayilar[gun, i];
            }
        }

        if (rapor.Saatler.Count > 0)
        {
            var alan = sayfa.Range(3, 2, 9, 1 + rapor.Saatler.Count);
            alan.AddConditionalFormat().ColorScale().LowestValue(Krem).HighestValue(Bordo);
            alan.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        }

        sayfa.Column(1).Width = 14;
        sayfa.Columns(2, 1 + Math.Max(1, rapor.Saatler.Count)).Width = 8;
    }

    private static void StokSayfasi(XLWorkbook kitap, IReadOnlyList<StokRaporSatiri> stok)
    {
        var sayfa = kitap.Worksheets.Add("Stok");
        Baslik(sayfa, 1, "Malzeme", "Birim", "Giriş", "Tüketim", "Fire", "Sayım farkı", "Şu an", "Kritik seviye", "Kritik");
        var satir = 2;
        foreach (var m in stok)
        {
            sayfa.Cell(satir, 1).Value = m.MalzemeAdi;
            sayfa.Cell(satir, 2).Value = m.Birim switch
            {
                Domain.Stok.OlcuBirimi.Gram => "g",
                Domain.Stok.OlcuBirimi.Mililitre => "ml",
                _ => "adet",
            };
            decimal[] miktarlar = [m.Giris, m.Tuketim, m.Fire, m.SayimFarki, m.Mevcut, m.KritikSeviye];
            for (var i = 0; i < miktarlar.Length; i++)
            {
                sayfa.Cell(satir, 3 + i).Value = miktarlar[i];
                sayfa.Cell(satir, 3 + i).Style.NumberFormat.Format = "#,##0.##";
            }

            sayfa.Cell(satir, 9).Value = m.KritikMi ? "Evet" : "Hayır";
            if (m.KritikMi)
            {
                sayfa.Row(satir).Style.Font.SetFontColor(Bordo).Font.SetBold();
            }

            satir++;
        }

        Bitir(sayfa, satir - 1, 9);
    }

    // ---- Biçim yardımcıları

    private static void Baslik(IXLWorksheet sayfa, int satir, params string[] basliklar)
    {
        for (var i = 0; i < basliklar.Length; i++)
        {
            sayfa.Cell(satir, i + 1).Value = basliklar[i];
        }

        var alan = sayfa.Range(satir, 1, satir, basliklar.Length);
        alan.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(Bordo);
    }

    private static void Tutarlar(IXLWorksheet sayfa, int satir, int ilkSutun, params Para[] tutarlar)
    {
        for (var i = 0; i < tutarlar.Length; i++)
        {
            var hucre = sayfa.Cell(satir, ilkSutun + i);
            hucre.Value = tutarlar[i].Tutar;
            hucre.Style.NumberFormat.Format = TutarBicimi;
        }
    }

    private static void Yuzde(IXLCell hucre, decimal yuzde)
    {
        hucre.Value = yuzde;
        hucre.Style.NumberFormat.Format = YuzdeBicimi;
    }

    private static void ToplamSatiri(IXLWorksheet sayfa, int satir, int sutun, int adet)
    {
        sayfa.Cell(satir, 1).Value = "Toplam";
        sayfa.Cell(satir, sutun).Value = adet;
        sayfa.Row(satir).Style.Font.SetBold().Border.SetTopBorder(XLBorderStyleValues.Thin);
    }

    /// <summary>Başlık satırını dondurur, süzgeç ekler ve sütunları içeriğe göre genişletir.</summary>
    private static void Bitir(IXLWorksheet sayfa, int sonVeriSatiri, int sutunSayisi)
    {
        sayfa.SheetView.FreezeRows(1);
        if (sonVeriSatiri >= 2)
        {
            sayfa.Range(1, 1, sonVeriSatiri, sutunSayisi).SetAutoFilter();
        }

        sayfa.Columns(1, sutunSayisi).AdjustToContents(8.0, 40.0);
    }
}
