using System.Text.Json;

namespace RestoranOtomasyonu.AI.Sohbet;

/// <summary>
/// Sağlayıcıdan bağımsız sohbet mesajı. Uygulama Claude ya da Gemini'nin kendi türlerini bilmez; her sağlayıcı
/// bu mesajları kendi biçimine çevirir.
/// </summary>
public abstract record SohbetMesaji;

public sealed record KullaniciMesaji(string Metin) : SohbetMesaji;

/// <summary>Modelin yanıtı: metin ve (varsa) çağırmak istediği araçlar.</summary>
/// <param name="SaglayiciVerisi">
/// Yanıtın sağlayıcıya özgü ham hali. Sonraki istekte olduğu gibi geri gönderilir: iki sağlayıcı da modelin
/// düşünce bloklarını (imzalarıyla) değiştirilmeden geri ister. Yalnızca onu üreten sağlayıcı okur.
/// </param>
public sealed record ModelMesaji(string Metin, IReadOnlyList<AracCagrisi> AracCagrilari, string SaglayiciAdi, object SaglayiciVerisi)
    : SohbetMesaji;

/// <summary>Araçların sonuçları; modele kullanıcı adına gönderilir.</summary>
public sealed record AracSonuclariMesaji(IReadOnlyList<AracSonucu> Sonuclar) : SohbetMesaji;

/// <param name="Id">Sağlayıcının çağrı kimliği; sonuç bu kimlikle eşleştirilir.</param>
/// <param name="Girdi">Modelin araca verdiği parametreler (JSON nesnesi).</param>
public sealed record AracCagrisi(string Id, string Ad, JsonElement Girdi);

/// <param name="Icerik">Aracın JSON sonucu ya da hata mesajı.</param>
public sealed record AracSonucu(string CagriId, string AracAdi, string Icerik, bool HataMi);

/// <summary>Modele tanıtılan bir araç.</summary>
/// <param name="ParametreSemasi">Parametrelerin JSON şeması (type: object).</param>
public sealed record AracTanimi(string Ad, string Aciklama, JsonElement ParametreSemasi);

/// <summary>Modelin ne kadar düşüneceği. Düşük: hızlı ve ucuz; orta: çok adımlı sorular için.</summary>
public enum Ozen
{
    Dusuk,
    Orta,
}

/// <param name="CiktiSemasi">Verilirse yanıt bu JSON şemasına uyan tek bir nesne olur (yapılandırılmış çıktı).</param>
public sealed record ModelIstegi(
    string Sistem,
    IReadOnlyList<SohbetMesaji> Mesajlar,
    IReadOnlyList<AracTanimi> Araclar,
    JsonElement? CiktiSemasi,
    Ozen Ozen,
    int EnFazlaCikti = 16000);

public enum BitisNedeni
{
    /// <summary>Model yanıtını bitirdi.</summary>
    Tamamlandi,

    /// <summary>Model araç çağırdı; sonuçları bekliyor.</summary>
    AracBekliyor,

    /// <summary>Yanıt, çıktı sınırına takılıp yarıda kesildi.</summary>
    Kesildi,
}

public sealed record ModelYaniti(ModelMesaji Mesaj, BitisNedeni Neden, long GirdiToken, long CiktiToken);

/// <summary>Yapay zeka çağrısı başarısız oldu; <see cref="Exception.Message"/> kullanıcıya gösterilebilir.</summary>
public sealed class YapayZekaIstisnasi(string mesaj, Exception? ic = null) : Exception(mesaj, ic);
