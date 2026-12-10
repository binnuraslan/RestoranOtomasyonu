namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Menüde yeri olan ama ekranı henüz eklenmemiş bölümler için geçici sayfa. Arayüz aşaması
/// tamamlandığında hiçbir menü öğesi bu sayfayı kullanmayacaktır.
/// </summary>
public sealed class YapimdaViewModel(string baslik, string aciklama) : ViewModelBase
{
    public string Baslik { get; } = baslik;

    public string Aciklama { get; } = aciklama;
}
