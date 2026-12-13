using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>
/// Yönetim ekranlarının sağındaki düzenleme formu. Formun ilk halini saklar ve alanlardan biri değişince
/// <see cref="DegistiMi"/>'yi günceller; böylece kaydedilmemiş değişiklik varken başka kayda geçilmeden önce uyarılır.
/// </summary>
/// <remarks>Doğrulama formda değil iş katmanındadır; hatalı bilgi kaydedilmek istenince sayfa hata kartında gösterir.</remarks>
public abstract class KayitFormu(bool yeniMi) : ObservableObject
{
    private object? _ilkHali;

    /// <summary>Yeni kayıt mı ekleniyor, yoksa var olan mı düzenleniyor?</summary>
    public bool YeniMi { get; } = yeniMi;

    public bool DuzenlemeMi => !YeniMi;

    /// <summary>Formun düzenlenebilir alanlarının değerleri (ör. bir demet); eşitlik karşılaştırması için.</summary>
    protected abstract object Degerler { get; }

    public bool DegistiMi => _ilkHali is not null && !Equals(_ilkHali, Degerler);

    /// <summary>Türetilen sınıf, alanları doldurduktan sonra kurucusunun sonunda çağırır.</summary>
    protected void IlkHaliniKaydet()
    {
        _ilkHali = Degerler;
        OnPropertyChanged(nameof(DegistiMi));
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName != nameof(DegistiMi))
        {
            base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(DegistiMi)));
        }
    }
}
