namespace RestoranOtomasyonu.Business.Guvenlik;

/// <summary>
/// Parolaları geri döndürülemez biçimde özetler (hash) ve doğrular.
/// Veritabanında parolanın kendisi değil yalnızca özeti saklanır.
/// </summary>
public interface IParolaOzetleyici
{
    /// <summary>Parolayı rastgele bir tuzla (salt) özetler. Aynı parola her seferinde farklı bir özet üretir.</summary>
    string Ozetle(string parola);

    /// <summary>Parolanın, daha önce üretilmiş özetle eşleşip eşleşmediğini söyler.</summary>
    bool Dogrula(string parola, string ozet);
}
