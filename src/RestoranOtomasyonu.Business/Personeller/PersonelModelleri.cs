using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Business.Personeller;

/// <summary>Yeni personel eklerken seçilen görev. Her görev farklı bir <see cref="Personel"/> alt sınıfıdır.</summary>
public enum PersonelRolu
{
    Garson,
    Asci,
    Kasiyer,
    Yonetici,
}

/// <summary>Personel listesindeki bir satır.</summary>
public sealed record PersonelOzeti(
    int Id,
    string Ad,
    string Soyad,
    string AdSoyad,
    string KullaniciAdi,
    PersonelRolu Rol,
    string RolAdi,
    string? Telefon,
    DateOnly IseGirisTarihi,
    bool AktifMi,
    bool ParolaDegistirilmeli)
{
    internal static PersonelOzeti Olustur(Personel personel)
    {
        return new PersonelOzeti(
            personel.Id,
            personel.Ad,
            personel.Soyad,
            personel.AdSoyad,
            personel.KullaniciAdi,
            PersonelRoluUzantilari.Bul(personel),
            personel.RolAdi,
            personel.Telefon,
            personel.IseGirisTarihi,
            personel.AktifMi,
            personel.ParolaDegistirilmeli);
    }
}

/// <summary>Personel ekleme ve güncelleme formunun bilgileri.</summary>
public sealed record PersonelBilgisi(string Ad, string Soyad, string KullaniciAdi, string? Telefon);

public static class PersonelRoluUzantilari
{
    public static string GorunenAd(this PersonelRolu rol)
    {
        return rol switch
        {
            PersonelRolu.Garson => "Garson",
            PersonelRolu.Asci => "Aşçı",
            PersonelRolu.Kasiyer => "Kasiyer",
            PersonelRolu.Yonetici => "Yönetici",
            _ => throw new ArgumentOutOfRangeException(nameof(rol), rol, "Tanımsız rol."),
        };
    }

    internal static PersonelRolu Bul(Personel personel)
    {
        return personel switch
        {
            Garson => PersonelRolu.Garson,
            Asci => PersonelRolu.Asci,
            Kasiyer => PersonelRolu.Kasiyer,
            Yonetici => PersonelRolu.Yonetici,
            _ => throw new ArgumentOutOfRangeException(nameof(personel), personel.GetType().Name, "Tanımsız personel türü."),
        };
    }

    /// <summary>Seçilen göreve uygun alt sınıftan personel oluşturur (fabrika metodu).</summary>
    internal static Personel Olustur(this PersonelRolu rol, PersonelBilgisi bilgi, string parolaOzeti, DateOnly iseGirisTarihi)
    {
        return rol switch
        {
            PersonelRolu.Garson => new Garson(bilgi.Ad, bilgi.Soyad, bilgi.KullaniciAdi, parolaOzeti, iseGirisTarihi, bilgi.Telefon),
            PersonelRolu.Asci => new Asci(bilgi.Ad, bilgi.Soyad, bilgi.KullaniciAdi, parolaOzeti, iseGirisTarihi, bilgi.Telefon),
            PersonelRolu.Kasiyer => new Kasiyer(bilgi.Ad, bilgi.Soyad, bilgi.KullaniciAdi, parolaOzeti, iseGirisTarihi, bilgi.Telefon),
            PersonelRolu.Yonetici => new Yonetici(bilgi.Ad, bilgi.Soyad, bilgi.KullaniciAdi, parolaOzeti, iseGirisTarihi, bilgi.Telefon),
            _ => throw new Domain.Istisnalar.GecersizDegerIstisnasi("Görev", "Geçersiz bir görev seçildi."),
        };
    }
}
