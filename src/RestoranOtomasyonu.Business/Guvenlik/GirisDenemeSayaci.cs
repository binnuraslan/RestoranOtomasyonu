namespace RestoranOtomasyonu.Business.Guvenlik;

/// <summary>
/// Art arda hatalı giriş denemelerini kullanıcı adı başına sayar; sınır aşılınca o kullanıcı adıyla
/// girişi bir süre engeller. Parolanın deneme yanılmayla bulunmasını yavaşlatır.
/// </summary>
/// <remarks>
/// Sayaç uygulama belleğinde tutulur (singleton); uygulama yeniden başlayınca sıfırlanır.
/// Var olmayan kullanıcı adları da sayılır; böylece kilit mesajı bir kullanıcı adının var olup
/// olmadığını ele vermez.
/// </remarks>
public sealed class GirisDenemeSayaci(TimeProvider saat)
{
    public const int EnFazlaHataliDeneme = 5;
    public static readonly TimeSpan KilitSuresi = TimeSpan.FromMinutes(5);

    private readonly Dictionary<string, Durum> _durumlar = [];
    private readonly Lock _kilit = new();

    /// <summary>Kullanıcı adı kilitliyse kilidin açılmasına kalan süre; değilse <c>null</c>.</summary>
    public TimeSpan? KalanKilitSuresi(string kullaniciAdi)
    {
        lock (_kilit)
        {
            if (!_durumlar.TryGetValue(Anahtar(kullaniciAdi), out var durum) || durum.KilitBitisi is not { } bitis)
            {
                return null;
            }

            var kalan = bitis - saat.GetUtcNow();
            if (kalan > TimeSpan.Zero)
            {
                return kalan;
            }

            // Kilit süresi doldu: yeni denemeler sıfırdan sayılır.
            _durumlar.Remove(Anahtar(kullaniciAdi));
            return null;
        }
    }

    /// <summary>Hatalı bir denemeyi sayar.</summary>
    /// <returns>Bu deneme kilidi başlattıysa <c>true</c>.</returns>
    public bool HataliDenemeKaydet(string kullaniciAdi)
    {
        lock (_kilit)
        {
            var anahtar = Anahtar(kullaniciAdi);
            if (!_durumlar.TryGetValue(anahtar, out var durum))
            {
                durum = new Durum();
                _durumlar[anahtar] = durum;
            }

            durum.HataSayisi++;
            if (durum.HataSayisi < EnFazlaHataliDeneme)
            {
                return false;
            }

            durum.KilitBitisi = saat.GetUtcNow() + KilitSuresi;
            return true;
        }
    }

    /// <summary>Başarılı girişten sonra sayacı sıfırlar.</summary>
    public void Sifirla(string kullaniciAdi)
    {
        lock (_kilit)
        {
            _durumlar.Remove(Anahtar(kullaniciAdi));
        }
    }

    /// <summary>Kilit mesajı: "Çok sayıda hatalı deneme yapıldı. 4 dakika sonra tekrar deneyin."</summary>
    public static string KilitMesaji(TimeSpan kalan)
    {
        var dakika = Math.Max(1, (int)Math.Ceiling(kalan.TotalMinutes));
        return $"Çok sayıda hatalı deneme yapıldı. {dakika} dakika sonra tekrar deneyin.";
    }

    internal static string Anahtar(string kullaniciAdi)
    {
        return kullaniciAdi.Trim().ToLowerInvariant();
    }

    private sealed class Durum
    {
        public int HataSayisi { get; set; }

        public DateTimeOffset? KilitBitisi { get; set; }
    }
}
