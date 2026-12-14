using System.Text.Json;
using RestoranOtomasyonu.AI.Saglayicilar;
using RestoranOtomasyonu.AI.Sohbet;

namespace RestoranOtomasyonu.Tests.YapayZeka;

/// <summary>Sırayla, önceden yazılmış yanıtları veren sağlayıcı; gelen istekleri saklar. Ağa çıkmaz.</summary>
internal sealed class SahteSaglayici(string ad = "Sahte") : IYapayZekaSaglayici
{
    private readonly Queue<ModelYaniti> _yanitlar = new();

    public string Ad { get; } = ad;

    public string Model => "sahte-model";

    public bool HazirMi => true;

    public List<ModelIstegi> Istekler { get; } = [];

    public SahteSaglayici Metin(string metin, BitisNedeni neden = BitisNedeni.Tamamlandi)
    {
        _yanitlar.Enqueue(new ModelYaniti(new ModelMesaji(metin, [], Ad, metin), neden, 10, 5));
        return this;
    }

    public SahteSaglayici Arac(params (string Ad, object Girdi)[] cagrilar)
    {
        var liste = cagrilar.Select((c, i) => new AracCagrisi($"cagri-{_yanitlar.Count}-{i}", c.Ad, JsonSerializer.SerializeToElement(c.Girdi))).ToList();
        _yanitlar.Enqueue(new ModelYaniti(new ModelMesaji(string.Empty, liste, Ad, liste), BitisNedeni.AracBekliyor, 10, 5));
        return this;
    }

    public Task<ModelYaniti> YanitlaAsync(ModelIstegi istek, CancellationToken iptal = default)
    {
        Istekler.Add(istek);
        return Task.FromResult(_yanitlar.Dequeue());
    }
}
