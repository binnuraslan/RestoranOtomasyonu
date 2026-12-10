namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>Ekranda görünür olduğunu ve ekrandan kalktığını bilmesi gereken sayfalar (ör. kendini yenileyenler).</summary>
public interface ISayfaYasamDongusu
{
    void Gosterildi();

    void Gizlendi();
}

/// <summary>Kullanıcı başka bir ekrana geçmeden önce sorulması gereken bir şeyi olabilen sayfalar.</summary>
public interface IAyrilmaDenetimi
{
    /// <returns>Sayfadan ayrılınabilirse <c>true</c>; kullanıcı sayfada kalmayı seçtiyse <c>false</c>.</returns>
    Task<bool> AyrilabilirMiAsync();
}
