using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Testlerde tekrar eden nesne oluşturma işlerini toplayan yardımcı.</summary>
internal static class TestVerisi
{
    private static readonly DateOnly IseGiris = new(2025, 9, 1);

    public static Garson Garson(string kullaniciAdi = "ayse.garson")
    {
        return new Garson("Ayşe", "Yılmaz", kullaniciAdi, "ozet", IseGiris);
    }

    public static Asci Asci()
    {
        return new Asci("Mehmet", "Kaya", "mehmet.asci", "ozet", IseGiris);
    }

    public static Kasiyer Kasiyer()
    {
        return new Kasiyer("Zeynep", "Demir", "zeynep.kasa", "ozet", IseGiris);
    }

    public static Yonetici Yonetici()
    {
        return new Yonetici("Binnur", "Aslan", "binnur", "ozet", IseGiris);
    }
}
