namespace RestoranOtomasyonu.Domain.Rezervasyonlar;

/// <summary>Rezervasyonun durumu.</summary>
public enum RezervasyonDurumu
{
    /// <summary>Kayıtlı, müşteri bekleniyor.</summary>
    Onaylandi,

    /// <summary>Müşteri geldi ve masaya oturdu.</summary>
    Geldi,

    /// <summary>Müşteri rezervasyon saatinde gelmedi.</summary>
    Gelmedi,

    IptalEdildi,
}

/// <summary><see cref="RezervasyonDurumu"/> için kullanıcıya gösterilecek Türkçe adlar.</summary>
public static class RezervasyonDurumuUzantilari
{
    public static string GorunenAd(this RezervasyonDurumu durum)
    {
        return durum switch
        {
            RezervasyonDurumu.Onaylandi => "Onaylandı",
            RezervasyonDurumu.Geldi => "Geldi",
            RezervasyonDurumu.Gelmedi => "Gelmedi",
            RezervasyonDurumu.IptalEdildi => "İptal edildi",
            _ => throw new ArgumentOutOfRangeException(nameof(durum), durum, "Tanımsız rezervasyon durumu."),
        };
    }
}
