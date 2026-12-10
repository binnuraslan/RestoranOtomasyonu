using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Business.Siparisler;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Odemeler;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Odemeler;

/// <summary>Ödeme alındıktan sonraki hesap durumu.</summary>
/// <param name="ParaUstu">Nakit ödemede müşteriye verilecek para üstü; kartta <c>null</c>.</param>
public sealed record OdemeSonucu(SiparisDetayi Siparis, Para? ParaUstu)
{
    /// <summary>Bu ödemeyle hesabın tamamı ödendi ve masa boşaldı mı?</summary>
    public bool HesapKapandiMi => !Siparis.AcikMi;
}

/// <summary>
/// Kasiyerin hesap işlemleri: açık hesaplar, nakit ve kart ödeme, hesap bölme. Kalan tutarın tamamı
/// ödenince sipariş kendiliğinden kapanır ve masa boşalır.
/// </summary>
public sealed class OdemeServisi(IDepo<Siparis> siparisler, IslemBaglami baglam)
{
    /// <summary>
    /// Açık siparişler (ödenmeyi bekleyen masalar): önce hesabı isteyenler (ilk isteyen en üstte),
    /// sonra diğerleri masa numarasına göre.
    /// </summary>
    public async Task<IReadOnlyList<SiparisDetayi>> AcikHesaplariListeleAsync(CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.OdemeAlma, iptal);
        var liste = await siparisler.ListeleAsync(s => s.Durum == SiparisDurumu.Acik, iptal);
        return liste
            .OrderBy(s => s.HesapIstendiZamani ?? DateTime.MaxValue).ThenBy(s => s.Masa.No)
            .Select(s => SiparisDetayi.Olustur(s, baglam.Simdi))
            .ToList();
    }

    public async Task<SiparisDetayi> HesapGetirAsync(int siparisId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.OdemeAlma, iptal);
        return SiparisDetayi.Olustur(await BulAsync(siparisId, iptal), baglam.Simdi);
    }

    /// <param name="tutar">Hesaptan düşülecek tutar (hesap bölünüyorsa bu kişinin payı).</param>
    /// <param name="alinanTutar">Müşterinin verdiği para; para üstü bundan hesaplanır.</param>
    /// <exception cref="OdemeTutariAsildiIstisnasi">Tutar kalan hesaptan fazlaysa.</exception>
    public async Task<OdemeSonucu> NakitOdemeAlAsync(int siparisId, Para tutar, Para alinanTutar, CancellationToken iptal = default)
    {
        var kasiyer = await baglam.PersonelAsync(Yetki.OdemeAlma, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        var odeme = new NakitOdeme(tutar, alinanTutar, kasiyer, baglam.Simdi);
        siparis.OdemeAl(odeme);
        await baglam.KaydetAsync(iptal);
        return new OdemeSonucu(SiparisDetayi.Olustur(siparis, baglam.Simdi), odeme.ParaUstu);
    }

    /// <param name="onayKodu">POS fişindeki onay kodu (isteğe bağlı).</param>
    /// <exception cref="OdemeTutariAsildiIstisnasi">Tutar kalan hesaptan fazlaysa.</exception>
    public async Task<OdemeSonucu> KartOdemeAlAsync(int siparisId, Para tutar, string? onayKodu = null, CancellationToken iptal = default)
    {
        var kasiyer = await baglam.PersonelAsync(Yetki.OdemeAlma, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        siparis.OdemeAl(new KartOdeme(tutar, kasiyer, baglam.Simdi, onayKodu));
        await baglam.KaydetAsync(iptal);
        return new OdemeSonucu(SiparisDetayi.Olustur(siparis, baglam.Simdi), null);
    }

    /// <summary>Kalan tutarı kişi sayısına eşit bölme önerisi; kasiyer her payı ayrı ödeme olarak alır.</summary>
    public async Task<IReadOnlyList<Para>> EsitBolAsync(int siparisId, int kisiSayisi, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.OdemeAlma, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        return HesapBolucu.EsitBol(siparis.KalanTutar, kisiSayisi);
    }

    /// <summary>
    /// Ödenecek tutarı kalmamış siparişi (ör. %100 indirimle ikram edilmiş) ödeme almadan kapatır.
    /// </summary>
    public async Task<SiparisDetayi> OdemesizKapatAsync(int siparisId, CancellationToken iptal = default)
    {
        var kasiyer = await baglam.PersonelAsync(Yetki.OdemeAlma, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        siparis.OdemesizKapat(kasiyer, baglam.Simdi);
        baglam.Gunluge(
            IslemTuru.OdemesizKapatildi,
            kasiyer,
            $"{siparis.Masa} siparişi ödemesiz kapatıldı (ara toplam {siparis.AraToplam}, {siparis.Indirim?.Aciklama ?? "indirimsiz"}).");
        await baglam.KaydetAsync(iptal);
        return SiparisDetayi.Olustur(siparis, baglam.Simdi);
    }

    private async Task<Siparis> BulAsync(int siparisId, CancellationToken iptal)
    {
        return await siparisler.GetirAsync(siparisId, iptal) ?? throw new KayitBulunamadiIstisnasi("Sipariş", siparisId);
    }
}
