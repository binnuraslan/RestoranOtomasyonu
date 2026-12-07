using RestoranOtomasyonu.Business.Guvenlik;

namespace RestoranOtomasyonu.Tests.Sahteler;

/// <summary>Testleri hızlı tutmak için parolayı "ozet:" önekiyle "özetleyen" sahte özetleyici.</summary>
internal sealed class SahteParolaOzetleyici : IParolaOzetleyici
{
    public string Ozetle(string parola) => "ozet:" + parola;

    public bool Dogrula(string parola, string ozet) => ozet == "ozet:" + parola;
}
