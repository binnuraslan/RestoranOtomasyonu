using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Domain.Istisnalar;

/// <summary>
/// Stoktan, mevcut olandan fazla malzeme düşülmek istendiğinde fırlatılır
/// (ör. mutfağa gönderilen siparişin reçetesi için yeterli malzeme yoksa).
/// </summary>
public class StokYetersizIstisnasi : IsKuraliIstisnasi
{
    public StokYetersizIstisnasi(Malzeme malzeme, decimal gerekenMiktar)
        : base($"{malzeme.Ad} için stok yetersiz: {malzeme.Birim.MiktarYaz(gerekenMiktar)} gerekli, {malzeme.Birim.MiktarYaz(malzeme.MevcutMiktar)} mevcut.")
    {
        MalzemeAdi = malzeme.Ad;
        GerekenMiktar = gerekenMiktar;
        MevcutMiktar = malzeme.MevcutMiktar;
    }

    public string MalzemeAdi { get; }

    public decimal GerekenMiktar { get; }

    public decimal MevcutMiktar { get; }
}
