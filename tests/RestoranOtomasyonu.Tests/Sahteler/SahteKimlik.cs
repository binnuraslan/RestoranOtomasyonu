using System.Collections;
using System.Reflection;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Tests.Sahteler;

/// <summary>
/// Veritabanının yapacağı gibi, kaydedilen nesnelere ve onlara bağlı yeni nesnelere (ör. siparişin
/// kalemleri, malzemenin stok hareketleri) benzersiz kimlik verir. Kimlik dışarıya kapalı olduğu için
/// yansıma (reflection) kullanılır.
/// </summary>
internal static class SahteKimlik
{
    private static readonly PropertyInfo IdOzelligi = typeof(Varlik).GetProperty(nameof(Varlik.Id))!;
    private static int _sonId = 1000;

    /// <summary>Nesneye ve ulaşılabilen tüm bağlı nesnelere, kimliği yoksa yeni kimlik verir.</summary>
    public static T Ata<T>(T kok)
        where T : Varlik
    {
        Gez(kok, new HashSet<object>(ReferenceEqualityComparer.Instance));
        return kok;
    }

    private static void Gez(Varlik varlik, HashSet<object> gorulenler)
    {
        if (!gorulenler.Add(varlik))
        {
            return;
        }

        if (varlik.YeniMi)
        {
            IdOzelligi.SetValue(varlik, Interlocked.Increment(ref _sonId));
        }

        foreach (var ozellik in varlik.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (ozellik.GetIndexParameters().Length > 0)
            {
                continue;
            }

            if (typeof(Varlik).IsAssignableFrom(ozellik.PropertyType))
            {
                if (ozellik.GetValue(varlik) is Varlik bagli)
                {
                    Gez(bagli, gorulenler);
                }
            }
            else if (ozellik.PropertyType.IsGenericType
                && ozellik.PropertyType.GetGenericArguments() is [var oge]
                && typeof(Varlik).IsAssignableFrom(oge)
                && ozellik.GetValue(varlik) is IEnumerable koleksiyon)
            {
                foreach (var bagli in koleksiyon.OfType<Varlik>().ToList())
                {
                    Gez(bagli, gorulenler);
                }
            }
        }
    }
}
