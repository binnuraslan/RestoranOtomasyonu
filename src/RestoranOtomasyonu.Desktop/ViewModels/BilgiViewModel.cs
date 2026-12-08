using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Kurulum;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>Örnek verideki bir demo hesabı.</summary>
public sealed record DemoHesabi(string Rol, string KullaniciAdi, string Yetkiler);

/// <summary>
/// İlk kurulumdan hemen sonra bir kez gösterilen bilgi sayfası; buradan giriş ekranına geçilir.
/// </summary>
/// <remarks>
/// Demo hesapları yalnızca burada, örnek veri yüklendiği anda gösterilir; giriş ekranında kullanıcı adları
/// listelenmez (gerçek kullanımda kimin hangi kullanıcı adıyla girdiği ekranda görünmemelidir).
/// </remarks>
public sealed partial class BilgiViewModel : ViewModelBase
{
    private readonly Action _giriseGec;

    private BilgiViewModel(string baslik, string aciklama, IReadOnlyList<DemoHesabi> demoHesaplari, Action giriseGec)
    {
        Baslik = baslik;
        Aciklama = aciklama;
        DemoHesaplari = demoHesaplari;
        _giriseGec = giriseGec;
    }

    public string Baslik { get; }

    public string Aciklama { get; }

    public IReadOnlyList<DemoHesabi> DemoHesaplari { get; }

    public bool DemoHesaplariVar => DemoHesaplari.Count > 0;

    public string DemoParolasi => IlkKurulumServisi.OrnekVeriParolasi;

    public static BilgiViewModel OrnekVeriYuklendi(Action giriseGec)
    {
        return new BilgiViewModel(
            $"{Marka.RestoranAdi} hazır",
            "Son üç ayın siparişleri, rezervasyonları ve stok hareketleri yüklendi. " +
            "Aşağıdaki hesaplarla her rolün ekranları denenebilir.",
            [
                new DemoHesabi("Yönetici", "yonetici", "Tüm işlemler ve raporlar"),
                new DemoHesabi("Garson", "garson", "Masa, sipariş ve rezervasyon"),
                new DemoHesabi("Aşçı", "asci", "Mutfak ekranı"),
                new DemoHesabi("Kasiyer", "kasiyer", "Ödeme ve rezervasyon"),
            ],
            giriseGec);
    }

    public static BilgiViewModel YoneticiOlusturuldu(string kullaniciAdi, Action giriseGec)
    {
        return new BilgiViewModel(
            "Kurulum tamamlandı",
            $"\"{kullaniciAdi}\" kullanıcı adıyla yönetici hesabınız oluşturuldu. " +
            "Giriş yaptıktan sonra menüyü, masaları ve personeli tanımlayabilirsiniz.",
            [],
            giriseGec);
    }

    [RelayCommand]
    private void GiriseGec()
    {
        _giriseGec();
    }

}
