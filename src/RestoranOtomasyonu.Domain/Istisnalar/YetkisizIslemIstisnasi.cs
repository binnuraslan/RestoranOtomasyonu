using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Domain.Istisnalar;

/// <summary>
/// Bir personel, yetkisi olmayan bir işlemi yapmaya çalıştığında fırlatılır
/// (ör. garsonun indirim uygulaması). Pasif ya da silinmiş hesaplar hiçbir işlem yapamaz.
/// </summary>
public class YetkisizIslemIstisnasi : IsKuraliIstisnasi
{
    public YetkisizIslemIstisnasi(Personel personel, Yetki gerekenYetki)
        : base(MesajOlustur(personel, gerekenYetki))
    {
        GerekenYetki = gerekenYetki;
    }

    /// <summary>İşlem için gereken ve personelde bulunmayan yetki.</summary>
    public Yetki GerekenYetki { get; }

    private static string MesajOlustur(Personel personel, Yetki yetki)
    {
        if (!personel.AktifMi || personel.SilindiMi)
        {
            return $"{personel.AdSoyad} kullanıcısının hesabı aktif değil.";
        }

        return $"{personel.AdSoyad} ({personel.RolAdi}) bu işlem için yetkili değil. Gereken yetki: {yetki.GorunenAd()}.";
    }
}
