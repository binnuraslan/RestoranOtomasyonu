using System.ComponentModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Yönetim ekranlarının ortak düzeni: solda kayıtların tablosu, sağda seçilen kaydın formu. "Yeni" boş formu açar.
/// Formda kaydedilmemiş değişiklik varken başka bir kayda, sekmeye ya da bölüme geçilmek istenirse sorulur.
/// </summary>
/// <typeparam name="TModel">Tablodaki satır (iş katmanının okuma modeli).</typeparam>
/// <typeparam name="TForm">Sağdaki form.</typeparam>
public abstract partial class ListeFormSayfasiViewModel<TModel, TForm>(SayfaBaglami baglam)
    : SayfaViewModel(baglam), ISayfaYasamDongusu, IAyrilmaDenetimi
    where TModel : class
    where TForm : KayitFormu
{
    /// <summary>Seçimi kod değiştiriyor (yenileme ya da geri alma); kullanıcıya sorulmaz.</summary>
    private bool _secimKodla;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ListeBos))]
    public partial IReadOnlyList<TModel> Satirlar { get; private set; } = [];

    public bool ListeBos => Satirlar.Count == 0;

    [ObservableProperty]
    public partial TModel? SeciliSatir { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormVar), nameof(FormYok))]
    [NotifyCanExecuteChangedFor(nameof(KaydetCommand), nameof(GeriAlCommand))]
    public partial TForm? Form { get; private set; }

    public bool FormVar => Form is not null;

    public bool FormYok => Form is null;

    /// <summary>Ekran her gösterildiğinde liste yenilenir (ör. başka sekmede eklenen bölge masa formunda görünsün).</summary>
    public virtual void Gosterildi()
    {
        if (Form is not { DegistiMi: true })
        {
            _ = YukleAsync(SeciliSatir is { } secili ? Kimlik(secili) : null);
        }
    }

    public virtual void Gizlendi()
    {
    }

    /// <summary>Listeyi iş katmanından getirir; hata olursa sayfada gösterip <c>null</c> döndürür.</summary>
    protected abstract Task<IReadOnlyList<TModel>?> GetirAsync();

    protected abstract int Kimlik(TModel satir);

    /// <summary>Kaydın formunu oluşturur; <paramref name="satir"/> <c>null</c> ise yeni kayıt formu.</summary>
    protected abstract TForm FormOlustur(TModel? satir);

    /// <summary>Formu kaydeder (ekler ya da günceller).</summary>
    /// <returns>Kaydedilen kaydın kimliği; hata olduysa <c>null</c>.</returns>
    protected abstract Task<int?> FormuKaydetAsync(TForm form);

    /// <summary>Kayıt kaydedildikten sonra gösterilen bildirim.</summary>
    protected virtual string KaydedildiMesaji(TForm form) => form.YeniMi ? "Kayıt eklendi." : "Değişiklikler kaydedildi.";

    /// <summary>Listeyi getirir, verilen kaydı seçer ve formunu açar.</summary>
    protected async Task YukleAsync(int? secilecekId)
    {
        var liste = await GetirAsync();
        if (liste is null)
        {
            return;
        }

        _secimKodla = true;
        Satirlar = liste;
        SeciliSatir = secilecekId is null ? null : liste.FirstOrDefault(s => Kimlik(s) == secilecekId);
        _secimKodla = false;
        FormuAc(SeciliSatir);
    }

    /// <summary>
    /// Yalnızca tabloyu yeniler; açık form (ve içindeki kaydedilmemiş yazılar) olduğu gibi kalır.
    /// Formun dışında anında kaydedilen değişikliklerden (ör. fiyat, reçete) sonra kullanılır.
    /// </summary>
    protected async Task ListeyiYenileAsync()
    {
        var liste = await GetirAsync();
        if (liste is null)
        {
            return;
        }

        var seciliId = SeciliSatir is { } secili ? Kimlik(secili) : (int?)null;
        _secimKodla = true;
        Satirlar = liste;
        SeciliSatir = seciliId is null ? null : liste.FirstOrDefault(s => Kimlik(s) == seciliId);
        _secimKodla = false;
    }

    partial void OnSeciliSatirChanged(TModel? oldValue, TModel? newValue)
    {
        if (!_secimKodla)
        {
            _ = SecimDegistiAsync(oldValue, newValue);
        }
    }

    partial void OnFormChanged(TForm? oldValue, TForm? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.PropertyChanged -= FormDegisti;
        }

        if (newValue is not null)
        {
            newValue.PropertyChanged += FormDegisti;
        }
    }

    private void FormDegisti(object? gonderen, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KayitFormu.DegistiMi))
        {
            KaydetCommand.NotifyCanExecuteChanged();
            GeriAlCommand.NotifyCanExecuteChanged();
        }
    }

    private async Task SecimDegistiAsync(TModel? onceki, TModel? yeni)
    {
        if (Form is { DegistiMi: true } && !await DegisiklikleriBirakAsync())
        {
            // Tablo, seçim olayını bitirdikten sonra eski satıra dönülür.
            Dispatcher.UIThread.Post(() =>
            {
                _secimKodla = true;
                SeciliSatir = onceki;
                _secimKodla = false;
            });
            return;
        }

        HataMesaji = null;
        FormuAc(yeni);
    }

    private void FormuAc(TModel? satir)
    {
        Form = satir is null ? null : FormOlustur(satir);
    }

    [RelayCommand]
    private async Task YenileAsync()
    {
        if (await AyrilabilirMiAsync())
        {
            await YukleAsync(SeciliSatir is { } secili ? Kimlik(secili) : null);
        }
    }

    [RelayCommand]
    private async Task YeniAsync()
    {
        if (!await AyrilabilirMiAsync())
        {
            return;
        }

        _secimKodla = true;
        SeciliSatir = null;
        _secimKodla = false;
        HataMesaji = null;
        Form = FormOlustur(null);
    }

    private bool KaydedilebilirMi()
    {
        return Form is { YeniMi: true } or { DegistiMi: true };
    }

    [RelayCommand(CanExecute = nameof(KaydedilebilirMi))]
    private async Task KaydetAsync()
    {
        var form = Form!;
        if (await FormuKaydetAsync(form) is { } id)
        {
            Baglam.Bildirimler.Goster(KaydedildiMesaji(form));
            await YukleAsync(id);
        }
    }

    private bool GeriAlinabilirMi()
    {
        return Form is { YeniMi: true } or { DegistiMi: true };
    }

    /// <summary>Formdaki değişiklikleri bırakır; yeni kayıt formuysa kapatır.</summary>
    [RelayCommand(CanExecute = nameof(GeriAlinabilirMi))]
    private void GeriAl()
    {
        HataMesaji = null;
        FormuAc(SeciliSatir);
    }

    public async Task<bool> AyrilabilirMiAsync()
    {
        return Form is not { DegistiMi: true } || await DegisiklikleriBirakAsync();
    }

    /// <summary>Seçili kaydı silmeden (ya da kaldırmadan) önce sorar, onaylanırsa yapar ve listeyi yeniler.</summary>
    protected async Task OnaylayipYapAsync<TServis>(
        string baslik,
        string aciklama,
        string onayMetni,
        Func<TServis, Task> islem,
        string basariMesaji,
        int? sonraSecilecekId = null)
        where TServis : notnull
    {
        var yanit = await Baglam.Kaplama.SorAsync(new SoruKartiViewModel(baslik, aciklama, onayMetni));
        if (yanit is not null && await YurutAsync(islem, basariMesaji))
        {
            await YukleAsync(sonraSecilecekId);
        }
    }

    private async Task<bool> DegisiklikleriBirakAsync()
    {
        var yanit = await Baglam.Kaplama.SorAsync(new SoruKartiViewModel(
            "Kaydedilmemiş değişiklikler",
            "Formdaki değişiklikler kaydedilmedi. Kaydetmeden devam ederseniz silinecekler.",
            "Kaydetmeden devam et"));
        return yanit is not null;
    }
}
