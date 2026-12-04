using System.Collections.Frozen;

namespace RestoranOtomasyonu.Domain.Personeller;

/// <summary>Tüm işlemlere yetkili personel: menü, stok, personel, raporlar, iptal/indirim ve yapay zeka asistanı.</summary>
public sealed class Yonetici : Personel
{
    private static readonly FrozenSet<Yetki> TurYetkileri = Enum.GetValues<Yetki>().ToFrozenSet();

    public Yonetici(string ad, string soyad, string kullaniciAdi, string parolaOzeti, DateOnly iseGirisTarihi, string? telefon = null)
        : base(ad, soyad, kullaniciAdi, parolaOzeti, iseGirisTarihi, telefon)
    {
    }

    private Yonetici()
    {
    }

    public override string RolAdi => "Yönetici";

    public override IReadOnlySet<Yetki> Yetkiler => TurYetkileri;
}
