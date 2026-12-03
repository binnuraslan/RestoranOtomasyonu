# Restoran Otomasyonu

Masa servisli bir restoran için masaüstü otomasyon uygulaması. Garsonların masa siparişlerini aldığı, mutfağın siparişleri hazırladığı, kasanın ödemeleri kapattığı ve yöneticinin menü, stok, rezervasyon ve raporları yönettiği bir sistem. Yapay zeka destekli yönetici asistanı ve menü önerisi içerir.

**Öğrenci:** Binnur Aslan – 250541084
**Ders:** Nesne Tabanlı Programlama – Dönem Projesi

> Proje geliştirme aşamasındadır.

## Kullanılan teknolojiler

- C# / .NET 10, Avalonia UI
- JetBrains Rider
- PostgreSQL 16 (Docker), Entity Framework Core
- Claude API (yapay zeka özellikleri)
- xUnit (birim testleri)

## Mimari

Uygulama, sorumlulukları birbirinden ayıran katmanlı bir yapıdadır:

| Proje | Sorumluluk |
|---|---|
| `RestoranOtomasyonu.Domain` | Varlık sınıfları, enum'lar, arayüzler (interface) ve özel istisnalar. Hiçbir katmana bağımlı değildir. |
| `RestoranOtomasyonu.DataAccess` | EF Core `DbContext`, tablo yapılandırmaları, migration'lar ve repository uygulamaları |
| `RestoranOtomasyonu.Business` | İş kuralları, doğrulama ve servisler. Yalnızca Domain'e bağımlıdır; veri erişimini arayüzler üzerinden kullanır. |
| `RestoranOtomasyonu.AI` | Yapay zeka sağlayıcıları ve asistan araçları |
| `RestoranOtomasyonu.Desktop` | Avalonia arayüzü (MVVM). Tüm katmanları bir araya getiren giriş noktası |
| `RestoranOtomasyonu.Tests` | Birim testleri ve katman bağımlılığı kurallarını denetleyen mimari testleri |

Bağımlılık yönü:

```
Desktop ──► Business ──► Domain
   │           ▲            ▲
   ├──► AI ────┘            │
   └──► DataAccess ─────────┘
```

Tüm NuGet paket sürümleri `Directory.Packages.props` dosyasında merkezi olarak, ortak derleme ayarları `Directory.Build.props` dosyasında tutulur.

## Kurulum ve çalıştırma

Gerekenler: .NET 10 SDK ve Docker.

1. Depoyu klonlayın.
2. `.env.example` dosyasını `.env` adıyla kopyalayın ve parolaları değiştirin.
3. Veritabanını başlatın:

   ```
   docker compose up -d
   ```

   PostgreSQL `localhost:5433`, pgAdmin `http://localhost:5051` adresinde çalışır.
4. `RestoranOtomasyonu.slnx` dosyasını Rider veya Visual Studio ile açıp `RestoranOtomasyonu.Desktop` projesini çalıştırın.

Komut satırından:

```
dotnet run --project src/RestoranOtomasyonu.Desktop
```

## Testler

```
dotnet test
```
