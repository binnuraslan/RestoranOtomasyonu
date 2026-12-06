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
4. Uygulamanın veritabanı bağlantı dizesini kaydedin. Parola repoya girmesin diye bağlantı dizesi
   [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) ile yalnızca sizin bilgisayarınızda tutulur.
   Proje klasöründe çalıştırılan aşağıdaki komut kullanıcı adı ve parolayı `.env` dosyasından kendisi okur:

   ```
   set -a; . ./.env; set +a; dotnet user-secrets set "ConnectionStrings:Restoran" "Host=localhost;Port=5433;Database=$POSTGRES_DB;Username=$POSTGRES_USER;Password=$POSTGRES_PASSWORD" --project src/RestoranOtomasyonu.Desktop
   ```

   Ortam değişkeni (`ConnectionStrings__Restoran`) verilirse user-secrets'taki değerin yerine o kullanılır.

5. `RestoranOtomasyonu.slnx` dosyasını Rider ile açıp `RestoranOtomasyonu.Desktop` projesini çalıştırın ya da komut satırından:

   ```
   dotnet run --project src/RestoranOtomasyonu.Desktop
   ```

Uygulama açılırken veritabanı tablolarını kendisi oluşturur (EF Core migration). Bağlantı dizesi eksikse,
Docker kapalıysa ya da parola yanlışsa hatanın nedenini ve çözüm komutunu gösterir.

### İlk açılış

Veritabanı boşsa uygulama iki seçenek sunar:

- **Örnek veriyle başla:** "Ruh-i Revan" adlı bir Türk mutfağı restoranı yaklaşık 15 saniyede hazırlanır:
  6 kategoride 33 ürün (reçeteleri ve alerjenleriyle), 42 malzeme ve 5 tedarikçi, 3 bölgede 20 masa,
  12 personel, 150 müşteri; son 90 günün yaklaşık 5.500 siparişi, ödemeleri, rezervasyonları ve stok hareketleri;
  bugün açık olan dört masa ve gelecek haftanın rezervasyonları.
- **Boş başla:** Yalnızca sizin yönetici hesabınız oluşturulur.

Örnek veri sabit bir tohumla üretildiği için her kurulumda aynıdır. Kayıtlar doğrudan tabloya yazılmaz;
her sipariş, ödeme ve stok hareketi Domain sınıflarının kendi metotlarıyla oluşturulur, böylece örnek veri de
iş kurallarına uyar (stok eksiye düşmez, ödeme hesabı aşmaz, rezervasyonlar çakışmaz).

Örnek verideki demo hesapları (hepsinin parolası `Ruhirevan2026`):

| Rol | Kullanıcı adı | Yetkiler |
|---|---|---|
| Yönetici | `yonetici` | Tüm işlemler ve raporlar |
| Garson | `garson` | Masa, sipariş ve rezervasyon |
| Aşçı | `asci` | Mutfak ekranı |
| Kasiyer | `kasiyer` | Ödeme ve rezervasyon |

Veritabanını sıfırlayıp ilk açılışı yeniden görmek için:

```
docker compose down -v && docker compose up -d
```

### Geliştirme

Migration oluşturmak için gereken `dotnet-ef` aracı depodaki araç listesinde tanımlıdır:

```
dotnet tool restore
dotnet ef migrations add MigrationAdi --project src/RestoranOtomasyonu.DataAccess
```

## Testler

```
dotnet test
```
