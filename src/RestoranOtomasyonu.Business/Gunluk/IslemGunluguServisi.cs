using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Gunluk;

/// <summary>İşlem günlüğü ekranındaki bir satır.</summary>
public sealed record IslemKaydiModeli(int Id, DateTime Zaman, IslemTuru Tur, string TurAdi, int? PersonelId, string Personel, string Aciklama)
{
    internal static IslemKaydiModeli Olustur(IslemKaydi kayit)
    {
        var personel = kayit.Personel is { } p ? $"{p.AdSoyad} ({kayit.KullaniciAdi})" : kayit.KullaniciAdi;
        return new IslemKaydiModeli(kayit.Id, kayit.Zaman, kayit.Tur, kayit.Tur.GorunenAd(), kayit.PersonelId, personel, kayit.Aciklama);
    }
}

/// <summary>Yöneticinin işlem günlüğünü tarih, işlem türü ve personele göre süzerek görüntülemesi.</summary>
public sealed class IslemGunluguServisi(IDepo<IslemKaydi> kayitlar, IslemBaglami baglam)
{
    /// <summary>En fazla bu kadar günlük aralık tek seferde listelenir.</summary>
    public const int EnFazlaGun = 92;

    /// <summary>Verilen günler arasındaki (ikisi de dahil, Türkiye saatiyle) kayıtları en yeniden eskiye listeler.</summary>
    public async Task<IReadOnlyList<IslemKaydiModeli>> ListeleAsync(
        DateOnly ilkGun,
        DateOnly sonGun,
        IslemTuru? tur = null,
        int? personelId = null,
        CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.IslemGunlugu, iptal);
        if (sonGun < ilkGun)
        {
            throw new GecersizDegerIstisnasi("Tarih aralığı", "Bitiş günü başlangıç gününden önce olamaz.");
        }

        if (sonGun.DayNumber - ilkGun.DayNumber >= EnFazlaGun)
        {
            throw new GecersizDegerIstisnasi("Tarih aralığı", $"En fazla {EnFazlaGun} günlük aralık seçilebilir.");
        }

        var (baslangic, bitis) = TarihAraligi.Utc(ilkGun, sonGun);
        var liste = await kayitlar.ListeleAsync(
            k => k.Zaman >= baslangic && k.Zaman < bitis
                && (tur == null || k.Tur == tur)
                && (personelId == null || k.PersonelId == personelId),
            iptal);
        return liste.OrderByDescending(k => k.Zaman).ThenByDescending(k => k.Id).Select(IslemKaydiModeli.Olustur).ToList();
    }
}
