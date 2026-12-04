using System.Collections.Frozen;

namespace RestoranOtomasyonu.Domain.Personeller;

/// <summary>Masaları açan, sipariş alıp mutfağa gönderen ve rezervasyonları karşılayan personel.</summary>
public sealed class Garson : Personel
{
    private static readonly FrozenSet<Yetki> TurYetkileri = new[] { Yetki.SiparisYonetimi, Yetki.RezervasyonYonetimi }.ToFrozenSet();

    public Garson(string ad, string soyad, string kullaniciAdi, string parolaOzeti, DateOnly iseGirisTarihi, string? telefon = null)
        : base(ad, soyad, kullaniciAdi, parolaOzeti, iseGirisTarihi, telefon)
    {
    }

    private Garson()
    {
    }

    public override string RolAdi => "Garson";

    public override IReadOnlySet<Yetki> Yetkiler => TurYetkileri;
}
