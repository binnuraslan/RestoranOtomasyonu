using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>
/// Ekranda bir kart ya da satır olarak görünen, iş katmanından gelen <typeparamref name="TModel"/>'i saran öğe.
/// Veri yenilendiğinde öğe yeniden oluşturulmaz, yalnızca modeli değişir; böylece 5 saniyelik yenileme sırasında
/// basılmakta olan düğme ya da odak kaybolmaz.
/// </summary>
public abstract class GuncellenenOge<TModel>(TModel model) : ObservableObject
{
    public TModel Model { get; private set; } = model;

    public void Guncelle(TModel yeni)
    {
        Model = yeni;
        ModelDegisti();

        // Boş ad, tüm özelliklerin değiştiğini bildirir: öğenin metinleri modelden ve saatten türetilir.
        OnPropertyChanged(string.Empty);
    }

    /// <summary>Alt listesi olan öğeler (ör. mutfak fişindeki ürünler) bunları burada eşitler.</summary>
    protected virtual void ModelDegisti()
    {
    }
}

/// <summary>Ekrandaki bir listeyi yeni gelen verilerle, değişmeyen öğeleri koruyarak eşitler.</summary>
public static class ListeEsitleyici
{
    public static void Esitle<TOge, TModel, TKimlik>(
        this ObservableCollection<TOge> liste,
        IReadOnlyList<TModel> modeller,
        Func<TModel, TKimlik> kimlik,
        Func<TModel, TOge> olustur)
        where TOge : GuncellenenOge<TModel>
        where TKimlik : IEquatable<TKimlik>
    {
        var kalanlar = modeller.Select(kimlik).ToHashSet();
        for (var i = liste.Count - 1; i >= 0; i--)
        {
            if (!kalanlar.Contains(kimlik(liste[i].Model)))
            {
                liste.RemoveAt(i);
            }
        }

        for (var i = 0; i < modeller.Count; i++)
        {
            var eski = -1;
            for (var j = i; j < liste.Count && eski < 0; j++)
            {
                if (kimlik(liste[j].Model).Equals(kimlik(modeller[i])))
                {
                    eski = j;
                }
            }

            if (eski < 0)
            {
                liste.Insert(i, olustur(modeller[i]));
                continue;
            }

            if (eski != i)
            {
                liste.Move(eski, i);
            }

            liste[i].Guncelle(modeller[i]);
        }
    }
}
