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

### Nesne tabanlı tasarım

İş kuralları, verinin sahibi olan sınıfların içinde korunur (zengin domain modeli): özellikler dışarıdan değiştirilemez, her değişiklik doğrulama yapan bir metotla olur.

| OOP kavramı | Projedeki karşılığı |
|---|---|
| Kapsülleme | `private set` özellikler; `Siparis.KalemEkle()`, `Malzeme.Tuket()` gibi kural denetleyen metotlar; salt okunur koleksiyonlar |
| Kalıtım | `Personel` → `Garson`, `Asci`, `Kasiyer`, `Yonetici`; `Odeme` → `NakitOdeme`, `KartOdeme`; `Varlik` → `DenetlenebilirVarlik` → `YumusakSilinebilirVarlik` |
| Çok biçimlilik | Her personel türünün kendi `Yetkiler` kümesi; `Indirim.Hesapla()` (yüzde / tutar); `Odeme.FisAciklamasi()`; `Personel.Sil()` override |
| Soyut sınıf ve arayüz | `Personel`, `Odeme`, `Indirim`, `Varlik`; `IDenetlenebilir`, `IYumusakSilinebilir` (açık arayüz uygulamasıyla) |
| Değer nesnesi ve operatör aşırı yükleme | `Para` (`+`, `-`, `*`, karşılaştırma; negatif olamaz, TL biçiminde yazılır) |
| Koleksiyonlar ve generic yapılar | `Dictionary` ile sipariş kalemi durum geçiş tablosu ve reçete malzeme ihtiyacı; `FrozenSet<Yetki>`; `IReadOnlyCollection<T>` |
| İstisna yönetimi | `IsKuraliIstisnasi` temel sınıfından türeyen `StokYetersizIstisnasi`, `YetkisizIslemIstisnasi`, `RezervasyonCakismasiIstisnasi` vb. |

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
