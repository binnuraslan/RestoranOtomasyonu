using System.Collections.Frozen;

namespace RestoranOtomasyonu.Domain.Personeller;

/// <summary>Ödemeleri alıp hesapları kapatan ve rezervasyonlarla ilgilenen personel.</summary>
public sealed class Kasiyer : Personel
{
    private static readonly FrozenSet<Yetki> TurYetkileri = new[] { Yetki.OdemeAlma, Yetki.RezervasyonYonetimi }.ToFrozenSet();

    public Kasiyer(string ad, string soyad, string kullaniciAdi, string parolaOzeti, DateOnly iseGirisTarihi, string? telefon = null)
        : base(ad, soyad, kullaniciAdi, parolaOzeti, iseGirisTarihi, telefon)
    {
    }

    private Kasiyer()
    {
    }

    public override string RolAdi => "Kasiyer";

    public override IReadOnlySet<Yetki> Yetkiler => TurYetkileri;
}
