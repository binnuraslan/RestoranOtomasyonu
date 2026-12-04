using System.Collections.Frozen;

namespace RestoranOtomasyonu.Domain.Personeller;

/// <summary>Mutfak ekranından gelen kalemleri hazırlayan personel.</summary>
public sealed class Asci : Personel
{
    private static readonly FrozenSet<Yetki> TurYetkileri = new[] { Yetki.MutfakIslemleri }.ToFrozenSet();

    public Asci(string ad, string soyad, string kullaniciAdi, string parolaOzeti, DateOnly iseGirisTarihi, string? telefon = null)
        : base(ad, soyad, kullaniciAdi, parolaOzeti, iseGirisTarihi, telefon)
    {
    }

    private Asci()
    {
    }

    public override string RolAdi => "Aşçı";

    public override IReadOnlySet<Yetki> Yetkiler => TurYetkileri;
}
