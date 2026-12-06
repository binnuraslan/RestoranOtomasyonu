using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RestoranOtomasyonu.Desktop.Baslangic;
using RestoranOtomasyonu.Desktop.ViewModels;
using RestoranOtomasyonu.Desktop.Views;

namespace RestoranOtomasyonu.Desktop;

public partial class App : Application
{
    private IHost? _sunucu;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime masaustu)
        {
            _sunucu = UygulamaSunucusu.Olustur(masaustu.Args ?? []);
            masaustu.Exit += (_, _) => _sunucu.Dispose();

            var anaPencere = _sunucu.Services.GetRequiredService<AnaPencereViewModel>();
            masaustu.MainWindow = new AnaPencere { DataContext = anaPencere };

            // Açılış sayfası veritabanını hazırlar; sonucuna göre ilk kuruluma ya da sonraki sayfaya geçer.
            anaPencere.Git<BaslangicViewModel>().BaslatCommand.Execute(null);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
