# Restoran Otomasyonu

Masa servisli bir restoran için masaüstü otomasyon uygulaması: **Ruh-i Revan** adlı Türk mutfağı restoranı. Garsonların masa siparişlerini aldığı, mutfağın siparişleri hazırladığı, kasanın ödemeleri kapattığı ve yöneticinin menü, stok, rezervasyon, personel ve raporları yönettiği bir sistem. Yapay zeka destekli yönetici asistanı, gün sonu değerlendirmesi ve garson menü önerisi içerir (Claude ve Gemini).

![Salon planı](docs/ekranlar/02-salon.png)

**Öğrenci:** Binnur Aslan – 250541084
**Ders:** Nesne Tabanlı Programlama – Dönem Projesi

Yazılı rapor: [docs/Rapor.pdf](docs/Rapor.pdf) ([Word](docs/Rapor.docx)) · Sunum: [docs/Sunum.pdf](docs/Sunum.pdf) · Örnek rapor çıktıları: [docs/ornek-ciktilar](docs/ornek-ciktilar)

## Özellikler

| Rol | Ekranlar |
|---|---|
| Garson | Salon planı (boş / dolu / rezerve / hesap bekleyen masalar), sipariş, mutfağa gönderme, not, iptal (yönetici onaylı), indirim (yönetici onaylı), masa taşıma, garson devri, hesap isteme, servis bekleyenler, yapay zeka menü önerisi |
| Aşçı | Mutfak ekranı: bekleyen ve hazırlanan fişler, dokunarak ilerletme, geciken fişler, son dokunuşu geri alma |
| Kasiyer | Açık hesaplar, nakit / kart ödeme, para üstü, eşit bölme, parça ödeme, indirim (yönetici onaylı), fiş önizleme |
| Yönetici | Yukarıdakilerin hepsi; rezervasyonlar ve müşteriler, menü (fiyat geçmişi, reçete, alerjen), stok (giriş, fire, sayım, tedarikçi, kritik seviye uyarısı), personel, salon düzeni, işlem günlüğü, raporlar (grafikler, Excel ve PDF'e aktarma), yapay zeka asistanı |

Diğer: rol tabanlı yetki, PBKDF2 ile saklanan parolalar ve giriş kilitleme, oturum zaman aşımı, açık ve koyu tema, dokunmatik ekrana uygun düğmeler, 5 saniyede bir kendiliğinden yenilenen ekranlar.

| | |
|---|---|
| ![Sipariş ve menü önerisi](docs/ekranlar/04-menu-onerisi.png) | ![Mutfak](docs/ekranlar/05-mutfak.png) |
| ![Kasa](docs/ekranlar/06-kasa.png) | ![Raporlar](docs/ekranlar/12-rapor-satis.png) |
| ![Yapay zeka asistanı](docs/ekranlar/16-asistan.png) | ![Gün sonu değerlendirmesi](docs/ekranlar/17-gun-sonu.png) |

Tüm ekran görüntüleri: [docs/ekranlar](docs/ekranlar).

## Kullanılan teknolojiler

- C# / .NET 10, Avalonia UI 12 (MVVM, CommunityToolkit.Mvvm), Avalonia DataGrid
- JetBrains Rider
- PostgreSQL 16 (Docker), Entity Framework Core 10 (Npgsql)
- Yapay zeka: Anthropic Claude (resmi C# SDK, Claude Sonnet 5.5) ve Google Gemini (resmi Google.GenAI SDK, Gemini 3.5 Flash-Lite)
- Grafikler: LiveCharts2; dışa aktarma: ClosedXML (Excel) ve QuestPDF (PDF)
- xUnit (birim testleri)

Ders föyü arayüz için DevExpress'i öngörüyordu; dersin hocasının izniyle onun yerine açık kaynak Avalonia kullanıldı.

## Mimari

Uygulama, sorumlulukları birbirinden ayıran katmanlı bir yapıdadır:

| Proje | Sorumluluk |
|---|---|
| `RestoranOtomasyonu.Domain` | Varlık sınıfları, enum'lar, arayüzler (interface) ve özel istisnalar. Hiçbir katmana bağımlı değildir. |
| `RestoranOtomasyonu.DataAccess` | EF Core `DbContext`, tablo yapılandırmaları, migration'lar ve repository uygulamaları |
| `RestoranOtomasyonu.Business` | İş kuralları, doğrulama ve servisler. Yalnızca Domain'e bağımlıdır; veri erişimini arayüzler üzerinden kullanır. |
| `RestoranOtomasyonu.AI` | Yapay zeka: sağlayıcıdan bağımsız sohbet modeli, Claude ve Gemini sağlayıcıları, yalnızca okuyan asistan araçları |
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
| Çok biçimlilik | Her personel türünün kendi `Yetkiler` kümesi; `Indirim.Hesapla()` (yüzde / tutar); `Odeme.FisAciklamasi()`; `Personel.Sil()` override; `IYapayZekaSaglayici` (Claude / Gemini); `IRaporYazici` (Excel / PDF); `IAsistanAraci` (9 araç) |
| Soyut sınıf ve arayüz | `Personel`, `Odeme`, `Indirim`, `Varlik`, `YapayZekaSaglayiciTemeli` (şablon metot); `IDepo<T>`, `IUnitOfWork`, `IRaporKaynagi`, `IDenetlenebilir`, `IYumusakSilinebilir` (açık arayüz uygulamasıyla) |
| Değer nesnesi ve operatör aşırı yükleme | `Para` (`+`, `-`, `*`, karşılaştırma; negatif olamaz, TL biçiminde yazılır) |
| Koleksiyonlar ve generic yapılar | `Dictionary` ile sipariş kalemi durum geçiş tablosu ve reçete malzeme ihtiyacı; `FrozenSet<Yetki>`; `IReadOnlyCollection<T>` |
| İstisna yönetimi | `IsKuraliIstisnasi` temel sınıfından türeyen `StokYetersizIstisnasi`, `YetkisizIslemIstisnasi`, `RezervasyonCakismasiIstisnasi` vb. |

Tüm NuGet paket sürümleri `Directory.Packages.props` dosyasında merkezi olarak, ortak derleme ayarları `Directory.Build.props` dosyasında tutulur.

## Windows kurulum programı

Uygulamayı kaynak koddan derlemeden kurmak için `RuhiRevan-Kurulum-<sürüm>.exe` kullanılır:

1. [Docker Desktop](https://www.docker.com/products/docker-desktop/)'ı kurup açın.
2. Kurulum programını çalıştırın (yönetici izni gerekmez). Program dijital imzalı olmadığı için Windows SmartScreen uyarı verirse "Ek bilgi → Yine de çalıştır" seçin.
3. Son sayfada "Veritabanını şimdi başlat" işaretli kalsın. İlk seferde PostgreSQL görüntüsü indirilir.
4. Masaüstündeki "Ruh-i Revan" kısayoluyla uygulamayı açın.

Kurulum programı veritabanı parolasını kurulum sırasında rastgele üretir ve yalnızca o bilgisayara yazar; dosyanın içinde parola ya da anahtar yoktur. Yapay zeka anahtarları isteğe bağlı olarak `%APPDATA%\Microsoft\UserSecrets\ruhirevan-restoran-otomasyonu\secrets.json` dosyasına eklenir. Kaldırma işlemi veritabanını da siler.

Kurulum programını üretmek için (macOS ya da Linux; .NET 10 SDK ve [NSIS](https://nsis.sourceforge.io) gerekir, macOS'te `brew install makensis`):

```
kurulum/olustur.sh 1.0.0
```

Çıktı `kurulum/cikti/RuhiRevan-Kurulum-1.0.0.exe` dosyasıdır; uygulama .NET çalışma ortamıyla birlikte (self-contained) paketlenir.

## Kaynak koddan kurulum ve çalıştırma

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

Uygulama açılırken veritabanı tablolarını ve rapor görünümlerini (view) kendisi oluşturur (EF Core migration). Bağlantı dizesi eksikse,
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

### Yapay zeka anahtarları (isteğe bağlı)

Yapay zeka ekranları için en az bir anahtar gerekir; anahtar yoksa uygulama çalışır, yalnızca bu ekranlar kurulum bilgisini gösterir.
Anahtarlar da user-secrets ile yalnızca sizin bilgisayarınızda tutulur:

- **Gemini** (ücretsiz katman, kart gerekmez): [Google AI Studio](https://aistudio.google.com/apikey)'dan anahtar alın.
- **Claude** (ücretli, önceden kredi yüklenir): [Anthropic Console](https://console.anthropic.com)'dan anahtar alın.

```
dotnet user-secrets set "YapayZeka:GeminiAnahtari" "<anahtar>" --project src/RestoranOtomasyonu.Desktop
dotnet user-secrets set "YapayZeka:ClaudeAnahtari" "<anahtar>" --project src/RestoranOtomasyonu.Desktop
```

Gemini modeli isteğe bağlı olarak `YapayZeka:GeminiModeli` ayarıyla değiştirilebilir (varsayılan `gemini-3.5-flash-lite`).
Yapay zekaya müşteri adı ve telefonu gönderilmez; asistan verileri yalnızca okur, hiçbir kaydı değiştiremez.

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

310 birim testi: Domain kuralları (sipariş, ödeme, indirim, stok, rezervasyon), iş servisleri (sahte depo ve sahte saatle), raporlar, yapay zeka katmanı (sahte sağlayıcıyla; ağa çıkmaz) ve katman bağımlılığı kuralları.

## Yapay zeka araçlarının kullanımı

Bu projenin kodunun büyük bölümü, Anthropic'in Claude Code aracıyla (Claude Opus 5.5 modeli) yazıldı. Konu, kapsam, ekran ve iş kuralı kararları, renk paleti ve teknoloji seçimleri öğrenciye aittir; her aşama ayrı bir dalda geliştirilip pull request olarak incelendi ve öğrenci tarafından birleştirildi. Yapay zekanın yazdığı commit'lerde `Co-Authored-By: Claude` satırı bulunur. Ayrıntılar yazılı raporun "Yapay zeka araçlarının kullanımı" bölümündedir.
