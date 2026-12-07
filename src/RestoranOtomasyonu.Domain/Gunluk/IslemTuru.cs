namespace RestoranOtomasyonu.Domain.Gunluk;

/// <summary>İşlem günlüğüne yazılan kritik işlem türleri.</summary>
public enum IslemTuru
{
    GirisYapildi,

    /// <summary>Hatalı parola ya da bilinmeyen kullanıcı adıyla giriş denemesi.</summary>
    BasariliOlmayanGiris,

    /// <summary>Art arda hatalı denemeler yüzünden giriş geçici olarak engellendi.</summary>
    GirisKilitlendi,

    CikisYapildi,

    /// <summary>Oturum, uzun süre işlem yapılmadığı için kendiliğinden kapandı.</summary>
    OturumZamanAsimi,

    ParolaDegistirildi,
    ParolaSifirlandi,

    PersonelEklendi,
    PersonelGuncellendi,
    PersonelPasiflestirildi,
    PersonelAktiflestirildi,
    PersonelSilindi,

    /// <summary>Mutfağa gönderilmiş bir kalemin iptali.</summary>
    KalemIptalEdildi,

    SiparisIptalEdildi,
    IndirimUygulandi,
    IndirimKaldirildi,

    /// <summary>Hesabı kalmamış (ör. %100 indirimli) siparişin ödemesiz kapatılması.</summary>
    OdemesizKapatildi,

    MasaDevredildi,
    FiyatDegistirildi,
    FireKaydedildi,
    SayimYapildi,
}

/// <summary><see cref="IslemTuru"/> için kullanıcıya gösterilecek Türkçe adlar.</summary>
public static class IslemTuruUzantilari
{
    public static string GorunenAd(this IslemTuru tur)
    {
        return tur switch
        {
            IslemTuru.GirisYapildi => "Giriş",
            IslemTuru.BasariliOlmayanGiris => "Hatalı giriş denemesi",
            IslemTuru.GirisKilitlendi => "Giriş kilitlendi",
            IslemTuru.CikisYapildi => "Çıkış",
            IslemTuru.OturumZamanAsimi => "Oturum zaman aşımı",
            IslemTuru.ParolaDegistirildi => "Parola değiştirildi",
            IslemTuru.ParolaSifirlandi => "Parola sıfırlandı",
            IslemTuru.PersonelEklendi => "Personel eklendi",
            IslemTuru.PersonelGuncellendi => "Personel güncellendi",
            IslemTuru.PersonelPasiflestirildi => "Personel pasifleştirildi",
            IslemTuru.PersonelAktiflestirildi => "Personel aktifleştirildi",
            IslemTuru.PersonelSilindi => "Personel silindi",
            IslemTuru.KalemIptalEdildi => "Kalem iptali",
            IslemTuru.SiparisIptalEdildi => "Sipariş iptali",
            IslemTuru.IndirimUygulandi => "İndirim",
            IslemTuru.IndirimKaldirildi => "İndirim kaldırıldı",
            IslemTuru.OdemesizKapatildi => "Ödemesiz kapatma",
            IslemTuru.MasaDevredildi => "Masa devri",
            IslemTuru.FiyatDegistirildi => "Fiyat değişikliği",
            IslemTuru.FireKaydedildi => "Fire",
            IslemTuru.SayimYapildi => "Sayım",
            _ => throw new ArgumentOutOfRangeException(nameof(tur), tur, "Tanımsız işlem türü."),
        };
    }
}
