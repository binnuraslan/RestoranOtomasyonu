using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>Kullanıcının kaydetme penceresinde seçtiği dosya.</summary>
/// <param name="Ad">Dosyanın adı (ör. "Ruh-i Revan rapor 2026-12-14.pdf").</param>
/// <param name="YazmayaAc">Dosyayı yazmak için açar; var olan dosyanın üstüne yazılır.</param>
public sealed record SecilenDosya(string Ad, Func<Task<Stream>> YazmayaAc);

/// <summary>Kullanıcıya dosyayı nereye kaydedeceğini sorar (sayfalar pencereye doğrudan erişmez).</summary>
public interface IDosyaKaydedici
{
    /// <returns>Seçilen dosya; kullanıcı vazgeçtiyse <c>null</c>.</returns>
    Task<SecilenDosya?> SorAsync(string onerilenAd, string bicimAdi, string uzanti);
}

/// <summary>İşletim sisteminin kaydetme penceresini, ana pencerenin üstünde açar.</summary>
public sealed class PencereDosyaKaydedici : IDosyaKaydedici
{
    public async Task<SecilenDosya?> SorAsync(string onerilenAd, string bicimAdi, string uzanti)
    {
        var pencere = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow
            ?? throw new InvalidOperationException("Kaydetme penceresi için ana pencere bulunamadı.");
        var dosya = await pencere.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = $"Raporu {bicimAdi} olarak kaydet",
            SuggestedFileName = $"{onerilenAd}.{uzanti}",
            DefaultExtension = uzanti,
            ShowOverwritePrompt = true,
            FileTypeChoices = [new FilePickerFileType(bicimAdi) { Patterns = [$"*.{uzanti}"] }],
        });
        return dosya is null ? null : new SecilenDosya(dosya.Name, dosya.OpenWriteAsync);
    }
}

/// <summary>Panoya (kopyala-yapıştır belleği) metin yazar.</summary>
public interface IPano
{
    Task KopyalaAsync(string metin);
}

public sealed class PencerePanosu : IPano
{
    public async Task KopyalaAsync(string metin)
    {
        var pencere = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (pencere?.Clipboard is { } pano)
        {
            await pano.SetTextAsync(metin);
        }
    }
}
