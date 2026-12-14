using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;
using RestoranOtomasyonu.AI.Sohbet;

namespace RestoranOtomasyonu.AI.Saglayicilar;

/// <summary>
/// Anthropic Claude (resmi C# SDK). Güvenlik sınıflandırıcısı bir isteği yanıtlamazsa aynı istek, kategoriye
/// uygun başka bir Claude modeliyle yeniden yanıtlanır (sunucu tarafı yedek model; beta).
/// </summary>
public sealed class ClaudeSaglayici(string? anahtar) : YapayZekaSaglayiciTemeli(anahtar)
{
    public const string ModelAdi = "claude-sonnet-5-5";

    private const string YedekModelBetasi = "server-side-fallback-2026-07-01";

    private AnthropicClient? _istemci;

    public override string Ad => "Claude";

    public override string Model => ModelAdi;

    protected override async Task<ModelYaniti> GonderAsync(ModelIstegi istek, CancellationToken iptal)
    {
        _istemci ??= new AnthropicClient { ApiKey = Anahtar };
        var yanit = await _istemci.Beta.Messages.Create(IstekOlustur(istek), iptal);

        if (yanit.StopReason?.Raw() == "refusal")
        {
            throw new YapayZekaIstisnasi("Claude bu isteği yanıtlamadı. Soruyu farklı biçimde sormayı deneyin.");
        }

        var metin = new List<string>();
        var cagrilar = new List<AracCagrisi>();
        foreach (var blok in yanit.Content)
        {
            if (blok.TryPickText(out BetaTextBlock? yazi))
            {
                metin.Add(yazi.Text);
            }
            else if (blok.TryPickToolUse(out BetaToolUseBlock? arac))
            {
                cagrilar.Add(new AracCagrisi(arac.ID, arac.Name, JsonSerializer.SerializeToElement(arac.Input)));
            }
        }

        // Yanıtın tüm blokları (düşünce blokları dahil) bir sonraki istekte değiştirilmeden geri gönderilir.
        var ham = yanit.Content.Select(b => new BetaContentBlockParam(b.Json)).ToList();
        var neden = yanit.StopReason?.Raw() switch
        {
            "tool_use" when cagrilar.Count > 0 => BitisNedeni.AracBekliyor,
            "max_tokens" => BitisNedeni.Kesildi,
            _ => BitisNedeni.Tamamlandi,
        };
        return new ModelYaniti(
            new ModelMesaji(string.Join("\n", metin).Trim(), cagrilar, Ad, ham),
            neden,
            yanit.Usage.InputTokens,
            yanit.Usage.OutputTokens);
    }

    internal static MessageCreateParams IstekOlustur(ModelIstegi istek)
    {
        var cikti = new BetaOutputConfig { Effort = istek.Ozen == Ozen.Dusuk ? Effort.Low : Effort.Medium };
        if (istek.CiktiSemasi is { } sema)
        {
            cikti = cikti with { Format = new BetaJsonOutputFormat { Schema = Sozluk(sema) } };
        }

        var parametreler = new MessageCreateParams
        {
            Model = ModelAdi,
            MaxTokens = istek.EnFazlaCikti,
            Betas = [YedekModelBetasi],
            Fallbacks = new Default(),
            System = istek.Sistem,
            OutputConfig = cikti,
            Messages = istek.Mesajlar.Select(Cevir).ToList(),
        };
        return istek.Araclar.Count == 0
            ? parametreler
            : parametreler with { Tools = istek.Araclar.Select(a => (BetaToolUnion)AracCevir(a)).ToList() };
    }

    private static BetaMessageParam Cevir(SohbetMesaji mesaj)
    {
        return mesaj switch
        {
            KullaniciMesaji k => new BetaUserMessageParam { Content = k.Metin },
            ModelMesaji m => new BetaAssistantMessageParam { Content = (List<BetaContentBlockParam>)m.SaglayiciVerisi },
            AracSonuclariMesaji s => new BetaUserMessageParam
            {
                Content = s.Sonuclar
                    .Select(r => (BetaContentBlockParam)new BetaToolResultBlockParam { ToolUseID = r.CagriId, Content = r.Icerik, IsError = r.HataMi })
                    .ToList(),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(mesaj), mesaj.GetType().Name, "Tanımsız mesaj türü."),
        };
    }

    private static BetaTool AracCevir(AracTanimi arac)
    {
        var sema = arac.ParametreSemasi;
        return new BetaTool
        {
            Name = arac.Ad,
            Description = arac.Aciklama,
            InputSchema = new InputSchema
            {
                Properties = sema.TryGetProperty("properties", out var ozellikler) ? Sozluk(ozellikler) : [],
                Required = sema.TryGetProperty("required", out var zorunlu) ? zorunlu.EnumerateArray().Select(e => e.GetString()!).ToList() : [],
            },
        };
    }

    private static Dictionary<string, JsonElement> Sozluk(JsonElement nesne) =>
        nesne.EnumerateObject().ToDictionary(o => o.Name, o => o.Value.Clone());

    protected override string HataMesaji(Exception hata)
    {
        return hata switch
        {
            AnthropicUnauthorizedException or AnthropicForbiddenException =>
                "Claude API anahtarı geçersiz ya da yetkisiz. Anthropic Console'daki anahtarı denetleyin.",
            AnthropicRateLimitException => "Claude kullanım sınırına ulaşıldı. Biraz bekleyip yeniden deneyin.",
            AnthropicBadRequestException when hata.Message.Contains("credit", StringComparison.OrdinalIgnoreCase) =>
                "Claude kredisi bitti ya da harcama sınırına ulaşıldı. Anthropic Console'dan bakiyeyi denetleyin.",
            AnthropicOverloadedException or Anthropic5xxException => "Claude şu an yoğun. Biraz sonra yeniden deneyin ya da Gemini'yi seçin.",
            AnthropicIOException or HttpRequestException or TaskCanceledException => BaglantiMesaji,
            AnthropicServiceException => $"Claude isteği reddetti: {hata.Message}",
            _ => $"Claude'dan yanıt alınamadı: {hata.Message}",
        };
    }
}
