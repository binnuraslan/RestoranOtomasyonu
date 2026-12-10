using System.Collections.ObjectModel;
using Avalonia.Threading;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>Sağ altta birkaç saniye görünüp kaybolan kısa bildirim.</summary>
public sealed record Bildirim(string Mesaj);

/// <summary>
/// Başarılı işlemlerden sonra gösterilen kısa bildirimler ("Mutfağa gönderildi"). İş kuralı hataları
/// burada gösterilmez; onlar ilgili sayfanın üstünde, kullanıcı kapatana kadar kalan kırmızı kartta durur.
/// </summary>
public sealed class Bildirimler
{
    public static readonly TimeSpan GorunmeSuresi = TimeSpan.FromSeconds(4);

    /// <summary>Aynı anda en fazla bu kadar bildirim üst üste görünür; eskisi önce kaybolur.</summary>
    public const int EnFazlaBildirim = 3;

    public ObservableCollection<Bildirim> Liste { get; } = [];

    public void Goster(string mesaj)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var bildirim = new Bildirim(mesaj);
            Liste.Add(bildirim);
            while (Liste.Count > EnFazlaBildirim)
            {
                Liste.RemoveAt(0);
            }

            DispatcherTimer.RunOnce(() => Liste.Remove(bildirim), GorunmeSuresi);
        });
    }
}
