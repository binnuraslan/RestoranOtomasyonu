using RestoranOtomasyonu.Business.Kurulum;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>Örnek verideki bir demo hesabı.</summary>
public sealed record DemoHesabi(string Rol, string KullaniciAdi, string Yetkiler);

/// <summary>
/// Kurulum sonrası bilgi sayfası. Giriş ekranı eklendiğinde kurulum doğrudan oraya yönlenecek;
/// demo hesapları da giriş ekranında gösterilecektir.
/// </summary>
public sealed class BilgiViewModel : ViewModelBase
{
    private BilgiViewModel(string baslik, string aciklama, IReadOnlyList<DemoHesabi> demoHesaplari)
    {
        Baslik = baslik;
        Aciklama = aciklama;
        DemoHesaplari = demoHesaplari;
    }

    public string Baslik { get; }

    public string Aciklama { get; }

    public IReadOnlyList<DemoHesabi> DemoHesaplari { get; }

    public bool DemoHesaplariVar => DemoHesaplari.Count > 0;

    public string DemoParolasi => IlkKurulumServisi.OrnekVeriParolasi;

    public static BilgiViewModel OrnekVeriYuklendi()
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
            ]);
    }

    public static BilgiViewModel YoneticiOlusturuldu(string kullaniciAdi)
    {
        return new BilgiViewModel(
            "Kurulum tamamlandı",
            $"\"{kullaniciAdi}\" kullanıcı adıyla yönetici hesabınız oluşturuldu. " +
            "Giriş yaptıktan sonra menüyü, masaları ve personeli tanımlayabilirsiniz.",
            []);
    }

    public static BilgiViewModel KurulumYapilmis()
    {
        return new BilgiViewModel(
            $"{Marka.RestoranAdi}",
            "Veritabanı hazır ve kurulum daha önce yapılmış. Giriş ekranı arayüz aşamasında eklenecek.",
            []);
    }
}
