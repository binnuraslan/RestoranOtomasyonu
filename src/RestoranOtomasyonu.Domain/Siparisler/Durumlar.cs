namespace RestoranOtomasyonu.Domain.Siparisler;

/// <summary>Siparişin genel durumu.</summary>
public enum SiparisDurumu
{
    /// <summary>Masa açık; ürün eklenebilir, ödeme alınabilir.</summary>
    Acik,

    /// <summary>Hesabın tamamı ödendi; masa boşaldı.</summary>
    Kapandi,

    /// <summary>Sipariş yönetici onayıyla iptal edildi.</summary>
    IptalEdildi,
}

/// <summary>
/// Sipariş kaleminin mutfak akışındaki yeri. İzin verilen geçişler
/// <see cref="SiparisKalemi"/> sınıfındaki geçiş tablosunda tanımlıdır.
/// </summary>
public enum KalemDurumu
{
    /// <summary>Garson ekledi, henüz mutfağa gönderilmedi; serbestçe değiştirilebilir.</summary>
    Beklemede,

    /// <summary>Mutfağa gönderildi, aşçının sırasını bekliyor. Stok bu anda düşülür.</summary>
    MutfakSirasinda,

    Hazirlaniyor,

    /// <summary>Hazır; garsonun servis etmesini bekliyor.</summary>
    Hazir,

    ServisEdildi,

    /// <summary>Mutfağa gittikten sonra yönetici onayıyla iptal edildi; kullanılan malzeme fire sayılır.</summary>
    IptalEdildi,
}

/// <summary>Durum enum'ları için kullanıcıya gösterilecek Türkçe adlar.</summary>
public static class SiparisDurumUzantilari
{
    public static string GorunenAd(this SiparisDurumu durum)
    {
        return durum switch
        {
            SiparisDurumu.Acik => "Açık",
            SiparisDurumu.Kapandi => "Kapandı",
            SiparisDurumu.IptalEdildi => "İptal edildi",
            _ => throw new ArgumentOutOfRangeException(nameof(durum), durum, "Tanımsız sipariş durumu."),
        };
    }

    public static string GorunenAd(this KalemDurumu durum)
    {
        return durum switch
        {
            KalemDurumu.Beklemede => "Gönderilmedi",
            KalemDurumu.MutfakSirasinda => "Mutfak sırasında",
            KalemDurumu.Hazirlaniyor => "Hazırlanıyor",
            KalemDurumu.Hazir => "Hazır",
            KalemDurumu.ServisEdildi => "Servis edildi",
            KalemDurumu.IptalEdildi => "İptal edildi",
            _ => throw new ArgumentOutOfRangeException(nameof(durum), durum, "Tanımsız kalem durumu."),
        };
    }
}
