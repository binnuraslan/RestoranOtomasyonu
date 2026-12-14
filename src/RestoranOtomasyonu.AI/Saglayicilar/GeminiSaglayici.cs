using System.Text.Json;
using System.Text.Json.Nodes;
using Google.GenAI;
using RestoranOtomasyonu.AI.Sohbet;
using G = Google.GenAI.Types;

namespace RestoranOtomasyonu.AI.Saglayicilar;

/// <summary>
/// Google Gemini (resmi Google.GenAI .NET SDK). Ücretsiz katmanda kullanılabilir; bu katmanda gönderilen
/// içeriği Google kendi ürünlerini geliştirmek için kullanır, bu yüzden araçlar müşteri bilgisi döndürmez.
/// </summary>
/// <param name="model">Kullanılacak model; boşsa <see cref="ModelAdi"/>. Yoğunluk durumunda ayardan değiştirilebilir.</param>
public sealed class GeminiSaglayici(string? anahtar, string? model = null) : YapayZekaSaglayiciTemeli(anahtar)
{
    public const string ModelAdi = "gemini-3.5-flash-lite";

    /// <summary>Gemini bazı çağrılarda kimlik vermez; o zaman bu önekle yerel bir kimlik üretilir ve geri gönderilmez.</summary>
    private const string YerelKimlikOneki = "yerel-";

    private Client? _istemci;

    /// <summary>Tek bir isteğin en uzun süresi.</summary>
    public static readonly TimeSpan IstekZamanAsimi = TimeSpan.FromSeconds(90);

    /// <summary>İlk istek dahil deneme sayısı (yalnızca geçici hatalarda yeniden denenir).</summary>
    public static int DenemeSayisi { get; set; } = 2;

    public override string Ad => "Gemini";

    public override string Model { get; } = string.IsNullOrWhiteSpace(model) ? ModelAdi : model.Trim();

    protected override async Task<ModelYaniti> GonderAsync(ModelIstegi istek, CancellationToken iptal)
    {
        _istemci ??= new Client(apiKey: Anahtar, httpOptions: new G.HttpOptions
        {
            // SDK'nın varsayılanı 5 deneme ve 60 saniyeye kadar bekleme; ücretsiz sınıra takılınca ekran dakikalarca
            // donuk kalıyordu. Tek bir yeniden deneme yapılır, sonra kullanıcıya anlaşılır bir mesaj gösterilir.
            Timeout = (int)IstekZamanAsimi.TotalMilliseconds,
            RetryOptions = new G.HttpRetryOptions { Attempts = DenemeSayisi, InitialDelay = 2, MaxDelay = 5 },
        });
        var (gecmis, ayarlar) = IstekOlustur(istek);
        var yanit = await _istemci.Models.GenerateContentAsync(Model, gecmis, ayarlar, iptal);

        var aday = yanit.Candidates?.FirstOrDefault()
            ?? throw new YapayZekaIstisnasi("Gemini bu isteği yanıtlamadı. Soruyu farklı biçimde sormayı deneyin.");
        var neden = aday.FinishReason;
        if (neden == G.FinishReason.Safety || neden == G.FinishReason.ProhibitedContent || neden == G.FinishReason.Blocklist
            || neden == G.FinishReason.Spii || neden == G.FinishReason.Recitation)
        {
            throw new YapayZekaIstisnasi("Gemini bu isteği yanıtlamadı. Soruyu farklı biçimde sormayı deneyin.");
        }

        if (neden == G.FinishReason.MalformedFunctionCall || neden == G.FinishReason.UnexpectedToolCall)
        {
            throw new YapayZekaIstisnasi("Gemini geçersiz bir veri isteği üretti. Soruyu yeniden sormayı deneyin.");
        }

        // Düşünce imzaları parçaların içindedir; içerik bir sonraki istekte değiştirilmeden geri gönderilir.
        var icerik = aday.Content ?? new G.Content { Role = "model", Parts = [] };
        var metin = new List<string>();
        var cagrilar = new List<AracCagrisi>();
        foreach (var parca in icerik.Parts ?? [])
        {
            if (parca.FunctionCall is { } cagri)
            {
                var id = cagri.Id ?? $"{YerelKimlikOneki}{cagrilar.Count}";
                cagrilar.Add(new AracCagrisi(id, cagri.Name ?? string.Empty, JsonSerializer.SerializeToElement(cagri.Args ?? [])));
            }
            else if (parca.Text is { } yazi && parca.Thought != true)
            {
                metin.Add(yazi);
            }
        }

        var bitis = cagrilar.Count > 0
            ? BitisNedeni.AracBekliyor
            : neden == G.FinishReason.MaxTokens ? BitisNedeni.Kesildi : BitisNedeni.Tamamlandi;
        return new ModelYaniti(
            new ModelMesaji(string.Concat(metin).Trim(), cagrilar, Ad, icerik),
            bitis,
            yanit.UsageMetadata?.PromptTokenCount ?? 0,
            (yanit.UsageMetadata?.CandidatesTokenCount ?? 0) + (yanit.UsageMetadata?.ThoughtsTokenCount ?? 0));
    }

    internal static (List<G.Content> Gecmis, G.GenerateContentConfig Ayarlar) IstekOlustur(ModelIstegi istek)
    {
        var ayarlar = new G.GenerateContentConfig
        {
            SystemInstruction = new G.Content { Parts = [new G.Part { Text = istek.Sistem }] },
            ThinkingConfig = new G.ThinkingConfig { ThinkingLevel = istek.Ozen == Ozen.Dusuk ? G.ThinkingLevel.Low : G.ThinkingLevel.Medium },
            MaxOutputTokens = istek.EnFazlaCikti,
        };
        if (istek.Araclar.Count > 0)
        {
            ayarlar.Tools =
            [
                new G.Tool
                {
                    FunctionDeclarations = istek.Araclar
                        .Select(a => new G.FunctionDeclaration
                        {
                            Name = a.Ad,
                            Description = a.Aciklama,
                            ParametersJsonSchema = JsonNode.Parse(a.ParametreSemasi.GetRawText()),
                        })
                        .ToList(),
                },
            ];
        }

        if (istek.CiktiSemasi is { } sema)
        {
            ayarlar.ResponseMimeType = "application/json";
            ayarlar.ResponseJsonSchema = JsonNode.Parse(sema.GetRawText());
        }

        return (istek.Mesajlar.Select(Cevir).ToList(), ayarlar);
    }

    private static G.Content Cevir(SohbetMesaji mesaj)
    {
        return mesaj switch
        {
            KullaniciMesaji k => new G.Content { Role = "user", Parts = [new G.Part { Text = k.Metin }] },
            ModelMesaji m => (G.Content)m.SaglayiciVerisi,
            AracSonuclariMesaji s => new G.Content
            {
                Role = "user",
                Parts = s.Sonuclar
                    .Select(r => new G.Part
                    {
                        FunctionResponse = new G.FunctionResponse
                        {
                            Id = r.CagriId.StartsWith(YerelKimlikOneki, StringComparison.Ordinal) ? null : r.CagriId,
                            Name = r.AracAdi,
                            Response = new Dictionary<string, object> { [r.HataMi ? "error" : "output"] = Deger(r.Icerik) },
                        },
                    })
                    .ToList(),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(mesaj), mesaj.GetType().Name, "Tanımsız mesaj türü."),
        };
    }

    /// <summary>JSON olan sonuç nesne olarak, olmayan (ör. hata mesajı) düz metin olarak gönderilir.</summary>
    private static object Deger(string icerik)
    {
        try
        {
            return JsonSerializer.Deserialize<JsonElement>(icerik);
        }
        catch (JsonException)
        {
            return icerik;
        }
    }

    protected override string HataMesaji(Exception hata)
    {
        var mesaj = hata.Message;
        return hata switch
        {
            ClientError when mesaj.Contains("429") || mesaj.Contains("RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase) =>
                "Gemini ücretsiz kullanım sınırına ulaşıldı. Bir dakika bekleyip yeniden deneyin ya da Claude'u seçin.",
            ClientError when mesaj.Contains("API key", StringComparison.OrdinalIgnoreCase) || mesaj.Contains("401") || mesaj.Contains("403") =>
                "Gemini API anahtarı geçersiz. Google AI Studio'daki anahtarı denetleyin.",
            ClientError => $"Gemini isteği reddetti: {mesaj}",
            ServerError => "Gemini şu an yoğun. Biraz sonra yeniden deneyin ya da Claude'u seçin.",
            HttpRequestException or TaskCanceledException => BaglantiMesaji,
            _ => $"Gemini'den yanıt alınamadı: {mesaj}",
        };
    }
}
