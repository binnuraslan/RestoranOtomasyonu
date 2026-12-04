using System.Globalization;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Siparisler;

/// <summary>Siparişe uygulanabilecek indirim çeşitleri.</summary>
public enum IndirimTuru
{
    /// <summary>Ara toplamın yüzdesi kadar (ör. %10).</summary>
    Yuzde,

    /// <summary>Sabit tutar kadar (ör. 50 TL).</summary>
    Tutar,
}

/// <summary>
/// Siparişe uygulanan indirimin soyut tanımı. Her indirim türü, ara toplamdan ne kadar
/// düşüleceğini kendi <see cref="Hesapla"/> uygulamasıyla belirler (çok biçimlilik);
/// sipariş, indirimin hangi türde olduğunu bilmeden hesabını yapar.
/// </summary>
/// <remarks>
/// Değer nesnesi olarak <c>record</c> tanımlanmıştır: aynı tür ve değerdeki iki indirim eşittir.
/// Veritabanında siparişin <see cref="Siparis.IndirimTuru"/> ve <see cref="Siparis.IndirimDegeri"/>
/// sütunlarında saklanır ve <see cref="Olustur"/> ile yeniden kurulur.
/// </remarks>
public abstract record Indirim
{
    protected static readonly CultureInfo TurkceKultur = CultureInfo.GetCultureInfo("tr-TR");

    public abstract IndirimTuru Tur { get; }

    /// <summary>Veritabanında saklanan sayısal değer (yüzde oranı ya da TL tutarı).</summary>
    public abstract decimal Deger { get; }

    /// <summary>Kullanıcıya gösterilen açıklama (ör. "%10 indirim").</summary>
    public abstract string Aciklama { get; }

    /// <summary>Ara toplama göre indirim tutarını hesaplar. Sonuç hiçbir zaman ara toplamı aşmaz.</summary>
    public abstract Para Hesapla(Para araToplam);

    /// <summary>Saklanan tür ve değerden doğru alt sınıfı oluşturur (fabrika metodu).</summary>
    public static Indirim Olustur(IndirimTuru tur, decimal deger)
    {
        return tur switch
        {
            IndirimTuru.Yuzde => new YuzdeIndirim(deger),
            IndirimTuru.Tutar => new TutarIndirim(new Para(deger)),
            _ => throw new GecersizDegerIstisnasi("İndirim türü", "Tanımsız indirim türü."),
        };
    }
}

/// <summary>Ara toplamın belirli bir yüzdesi kadar indirim.</summary>
public sealed record YuzdeIndirim : Indirim
{
    public YuzdeIndirim(decimal oran)
    {
        if (oran <= 0 || oran > 100)
        {
            throw new GecersizDegerIstisnasi("İndirim oranı", "İndirim oranı 0'dan büyük, en fazla 100 olmalıdır.");
        }

        Oran = Kontrol.EnFazlaOndalik(oran, 2, "İndirim oranı");
    }

    /// <summary>Yüzde oranı (ör. %10 için 10).</summary>
    public decimal Oran { get; }

    public override IndirimTuru Tur => IndirimTuru.Yuzde;

    public override decimal Deger => Oran;

    public override string Aciklama => $"%{Oran.ToString("0.##", TurkceKultur)} indirim";

    public override Para Hesapla(Para araToplam)
    {
        return Para.Yuvarla(araToplam.Tutar * Oran / 100);
    }
}

/// <summary>Sabit tutarlı indirim. Ara toplamdan büyükse ara toplam kadar uygulanır.</summary>
public sealed record TutarIndirim : Indirim
{
    public TutarIndirim(Para tutar)
    {
        if (tutar.SifirMi)
        {
            throw new GecersizDegerIstisnasi("İndirim tutarı", "İndirim tutarı sıfırdan büyük olmalıdır.");
        }

        Tutar = tutar;
    }

    public Para Tutar { get; }

    public override IndirimTuru Tur => IndirimTuru.Tutar;

    public override decimal Deger => Tutar.Tutar;

    public override string Aciklama => $"{Tutar} indirim";

    public override Para Hesapla(Para araToplam)
    {
        return Para.EnKucugu(Tutar, araToplam);
    }
}
