using RestoranOtomasyonu.AI.Sohbet;

namespace RestoranOtomasyonu.AI.Saglayicilar;

/// <summary>
/// Bir yapay zeka sağlayıcısı (Claude, Gemini). Asistan, gün sonu yorumu ve menü önerisi yalnızca bu arayüzü
/// kullanır; hangi sağlayıcıyla konuştuklarını bilmezler (çok biçimlilik).
/// </summary>
public interface IYapayZekaSaglayici
{
    /// <summary>Ekranda görünen ad: "Claude", "Gemini".</summary>
    string Ad { get; }

    /// <summary>Kullanılan model (ör. "claude-sonnet-5-5").</summary>
    string Model { get; }

    /// <summary>API anahtarı girilmiş mi? Girilmemişse sağlayıcı seçilemez.</summary>
    bool HazirMi { get; }

    /// <exception cref="YapayZekaIstisnasi">Anahtar yoksa, sağlayıcı hata verdiyse ya da isteği yanıtlamadıysa.</exception>
    Task<ModelYaniti> YanitlaAsync(ModelIstegi istek, CancellationToken iptal = default);
}

/// <summary>
/// Sağlayıcıların ortak iskeleti (şablon metot): anahtar denetimi, başka sağlayıcının mesajlarını ayıklama ve
/// hata çevirisi buradadır; türetilen sınıf yalnızca isteği kendi SDK'sıyla gönderir ve kendi hatalarını çevirir.
/// </summary>
public abstract class YapayZekaSaglayiciTemeli(string? anahtar) : IYapayZekaSaglayici
{
    protected string Anahtar { get; } = anahtar?.Trim() ?? string.Empty;

    public abstract string Ad { get; }

    public abstract string Model { get; }

    public bool HazirMi => Anahtar.Length > 0;

    public async Task<ModelYaniti> YanitlaAsync(ModelIstegi istek, CancellationToken iptal = default)
    {
        if (!HazirMi)
        {
            throw new YapayZekaIstisnasi($"{Ad} için API anahtarı girilmemiş. Anahtarı user-secrets ile ekleyip uygulamayı yeniden başlatın.");
        }

        if (istek.Mesajlar.OfType<ModelMesaji>().Any(m => m.SaglayiciAdi != Ad))
        {
            throw new InvalidOperationException("Sohbette başka bir sağlayıcının mesajı var; sağlayıcı değişince sohbet yeniden başlamalıdır.");
        }

        try
        {
            return await GonderAsync(istek, iptal);
        }
        catch (YapayZekaIstisnasi)
        {
            throw;
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata)
        {
            throw new YapayZekaIstisnasi(HataMesaji(hata), hata);
        }
    }

    /// <summary>İsteği sağlayıcının SDK'sıyla gönderir ve yanıtı ortak biçime çevirir.</summary>
    protected abstract Task<ModelYaniti> GonderAsync(ModelIstegi istek, CancellationToken iptal);

    /// <summary>SDK'nın hatasını kullanıcıya gösterilecek Türkçe mesaja çevirir.</summary>
    protected abstract string HataMesaji(Exception hata);

    /// <summary>İnternete ulaşılamadığında ya da istek zaman aşımına uğradığında ortak mesaj.</summary>
    protected string BaglantiMesaji => $"{Ad}'a bağlanılamadı. İnternet bağlantınızı denetleyip yeniden deneyin.";
}
