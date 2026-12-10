namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Ana pencerede gösterilen sayfayı değiştirir. Sayfalar birbirini doğrudan oluşturmak yerine
/// bu arayüzü kullanır; böylece hangi sayfanın hangi servislere ihtiyaç duyduğunu DI kapsayıcısı çözer.
/// </summary>
public interface IGezgin
{
    /// <summary>O an gösterilen sayfa.</summary>
    ViewModelBase? Icerik { get; }

    /// <summary>Hazır oluşturulmuş bir sayfayı gösterir (parametre alan sayfalar için).</summary>
    void Git(ViewModelBase sayfa);

    /// <summary>Sayfayı DI kapsayıcısından oluşturup gösterir.</summary>
    TSayfa Git<TSayfa>() where TSayfa : ViewModelBase;
}
