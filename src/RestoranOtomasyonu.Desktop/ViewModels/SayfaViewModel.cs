using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RestoranOtomasyonu.AI.Sohbet;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// İş katmanını kullanan sayfaların ortak temeli. İş servislerini çağırmanın tek yolu
/// <see cref="YurutAsync{TServis}"/>'dir; bu metot her işlem için yeni bir DI kapsamı (ve dolayısıyla yeni bir
/// veritabanı bağlamı) açar ve hataları tek yerde, aynı şekilde ele alır:
/// <list type="bullet">
/// <item>Oturum kapanmışsa giriş ekranına, parola belirlenmemişse parola ekranına yönlendirir.</item>
/// <item>İş kuralı ihlallerinin anlaşılır mesajını sayfanın üstündeki kırmızı kartta gösterir.</item>
/// <item>Beklenmeyen hataları günlüğe yazar ve kullanıcıya genel bir mesaj gösterir.</item>
/// </list>
/// </summary>
public abstract partial class SayfaViewModel : ViewModelBase
{
    private readonly ILogger _gunluk;

    protected SayfaViewModel(SayfaBaglami baglam)
    {
        Baglam = baglam;
        _gunluk = baglam.Gunlukler.CreateLogger(GetType());
    }

    protected SayfaBaglami Baglam { get; }

    /// <summary>Oturum açmış personel; giriş ekranında <c>null</c>.</summary>
    protected AktifKullanici? Kullanici => Baglam.Oturum.Kullanici;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HataVar))]
    public partial string? HataMesaji { get; protected set; }

    public bool HataVar => HataMesaji is not null;

    [RelayCommand]
    private void HatayiKapat()
    {
        HataMesaji = null;
    }

    /// <summary>
    /// <typeparamref name="TServis"/>'i yeni bir kapsamda oluşturup <paramref name="islem"/>'i çalıştırır.
    /// </summary>
    /// <param name="basariMesaji">İşlem başarılı olursa sol altta gösterilecek kısa bildirim.</param>
    /// <returns>İşlem hatasız tamamlandıysa <c>true</c>.</returns>
    protected async Task<bool> YurutAsync<TServis>(Func<TServis, Task> islem, string? basariMesaji = null)
        where TServis : notnull
    {
        HataMesaji = null;
        var (basarili, hata) = await DeneAsync(islem);
        if (!basarili)
        {
            HataMesaji = hata;
            return false;
        }

        if (basariMesaji is not null)
        {
            Baglam.Bildirimler.Goster(basariMesaji);
        }

        return true;
    }

    /// <summary>
    /// <see cref="YurutAsync{TServis}"/> ile aynı işi yapar ama sayfadaki hata kartına dokunmaz; hatayı döndürür.
    /// Arka planda yapılan işlemler (ör. kendiliğinden yenileme) kullanıcının okuduğu hatayı silmesin diye kullanılır.
    /// </summary>
    /// <returns>
    /// Hata mesajı, işlem başarısız olsa da <c>null</c> olabilir: oturum kapandıysa kullanıcı başka ekrana yönlendirilmiştir.
    /// </returns>
    protected async Task<(bool Basarili, string? Hata)> DeneAsync<TServis>(Func<TServis, Task> islem)
        where TServis : notnull
    {
        try
        {
            await using var kapsam = Baglam.Kapsamlar.CreateAsyncScope();
            await islem(kapsam.ServiceProvider.GetRequiredService<TServis>());
            return (true, null);
        }
        catch (Exception hata)
        {
            return (false, HatayiEleAl(hata));
        }
    }

    /// <summary>
    /// Yönetici onayı gerektirebilen bir işlemi yürütür. Oturumdaki personelin <paramref name="gerekenYetki"/>
    /// yetkisi varsa işlem doğrudan yapılır; yoksa pencerenin üstünde yönetici onayı kartı açılır ve işlem,
    /// yerinde onay veren yöneticinin bilgileriyle yapılır (günlüğe ikisi de yazılır).
    /// </summary>
    /// <param name="islemAdi">Onay kartında yöneticiye gösterilecek işlem özeti (ör. "Masa 4 · 2× Adana iptali").</param>
    /// <returns>İşlem yapıldıysa <c>true</c>; hata olduysa ya da onay verilmediyse <c>false</c>.</returns>
    protected async Task<bool> OnayliYurutAsync<TServis>(
        Yetki gerekenYetki,
        string islemAdi,
        Func<TServis, YoneticiOnayi?, Task> islem,
        string? basariMesaji = null)
        where TServis : notnull
    {
        if (Kullanici?.YetkisiVarMi(gerekenYetki) != false)
        {
            // Yetkisi var (ya da oturum kapanmış: iş katmanı reddeder, kullanıcı girişe yönlendirilir).
            return await YurutAsync<TServis>(servis => islem(servis, null), basariMesaji);
        }

        HataMesaji = null;
        var kart = new YoneticiOnayiViewModel(
            islemAdi,
            gerekenYetki,
            async onay =>
            {
                await using var kapsam = Baglam.Kapsamlar.CreateAsyncScope();
                await islem(kapsam.ServiceProvider.GetRequiredService<TServis>(), onay);
            },
            HatayiEleAl);

        var onaylandi = await Baglam.Kaplama.SorAsync(kart) is not null;
        if (onaylandi && basariMesaji is not null)
        {
            Baglam.Bildirimler.Goster(basariMesaji);
        }

        return onaylandi;
    }

    /// <summary>Hatayı türüne göre ele alır ve kullanıcıya gösterilecek mesajı döndürür.</summary>
    private string? HatayiEleAl(Exception hata)
    {
        switch (hata)
        {
            case OturumGerekliIstisnasi:
                Baglam.Yonlendirici.OturumGerekli(hata.Message);
                return null;
            case ParolaDegistirilmeliIstisnasi:
                Baglam.Yonlendirici.ParolaBelirlemeyeGit();
                return null;
            case IsKuraliIstisnasi:
            case YapayZekaIstisnasi:
                return hata.Message;
            default:
                _gunluk.LogError(hata, "Beklenmeyen hata");
                return "İşlem tamamlanamadı. Veritabanı bağlantısını denetleyip yeniden deneyin. " +
                       $"Sorun sürerse yöneticinize şu ayrıntıyı iletin: {hata.GetType().Name}: {hata.Message}";
        }
    }
}
