# Canlı demo senaryosu

Sunum 5 dakika: yaklaşık 2 dakika slayt (`docs/Sunum.pptx`), 3 dakika canlı demo. Bu sayfa demonun adımlarını, sürelerini ve bir şey ters giderse ne yapılacağını anlatır. Slaytlarda söylenecekler PowerPoint'te her slaytın konuşma notlarında yazılı (Görünüm → Sunucu Görünümü).

## Sunumdan önce (10 dakika kala)

1. Docker Desktop'ı açın, proje klasöründe veritabanını başlatın: `docker compose up -d`.
2. Uygulamayı başlatın (`dotnet run --project src/RestoranOtomasyonu.Desktop` ya da Rider) ve **yönetici** hesabıyla girin. Demo hesapları README'nin "İlk açılış" bölümünde. Yönetici bütün ekranları görür, demo boyunca hesap değiştirmeye gerek kalmaz.
3. Salon ekranında **Masa 5**'in boş olduğuna bakın. Doluysa boş olan başka bir masayı kullanın.
4. İnternet bağlantısını denetleyin: Yapay zeka ekranında bir soru sorup yanıt geldiğini görün, sonra **Yeni sohbet**'e basın.
5. Bildirimleri kapatın (macOS: Odaklanma → Rahatsız Etme), PowerPoint ile uygulama arasında Cmd+Tab ile geçişi bir kez deneyin.
6. Oturum 10 dakika işlem yapılmazsa kapanır; demodan hemen önce uygulamada bir yere dokunun.

## Demo (yaklaşık 3 dakika)

| Süre | Ekran | Yapılacak | Söylenecek |
|---|---|---|---|
| 0:00 | **Salon** | Masa 5'e dokunun, kişi sayısını 2 seçin. | "Garson masayı açıyor; renkler masanın durumunu gösteriyor." |
| 0:20 | **Sipariş** | Soldaki menüden bir çorba ve bir ana yemek ekleyin. **Öneri al**'a basın, gelen öneri kartlarından birine dokunun. | "Yapay zeka masanın siparişine bakıp stokta olan ürünleri öneriyor; dokununca adisyona ekleniyor." |
| 1:00 | **Sipariş** | **Mutfağa gönder**'e basın. | "Gönderilen ürünler mutfak ekranına düşüyor ve stoktan malzeme düşülüyor." |
| 1:15 | **Mutfak** | Masa 5'in fişindeki bir ürüne iki kez dokunun (hazırlanıyor → hazır). | "Aşçı ürünleri dokunarak ilerletiyor; geciken fişler bordo çerçeveyle uyarıyor." |
| 1:35 | **Kasa** | Soldan Masa 5'in hesabını seçin, **Nakit**, **Alınan para** alanına toplamdan büyük bir tutar yazın, ödemeyi alın. | "Kasiyer para üstünü görüyor; hesap bölünerek ya da kartla da ödenebilir. Ödemelerin hesabı aşmasını veritabanındaki tetikleyici de engelliyor." |
| 2:05 | **Raporlar** | **Satış özeti** → **Bugün** → **Göster**. | "Yönetici satışları, ürünleri, personeli ve stoku raporlayıp Excel ya da PDF'e aktarabiliyor." |
| 2:25 | **Yapay zeka asistanı** | **Asistan** sekmesinde şunu sorun: *Bugün en çok hangi ürünler satıldı?* | "Asistan gereken veriyi araçlarla kendisi okuyor; neyi okuduğu yanıtın altında yazıyor. Hiçbir kaydı değiştiremiyor." |
| 2:55 | | Teşekkür edip soruları alın. | |

Zaman kalırsa: Yapay zeka ekranında **Gün sonu** → **Günü yorumla**, ya da açık bir masanın Sipariş ekranında **Masa işlemleri ▾** → **Masa değiştir** ile masa taşıma.

## Bir şey ters giderse

| Sorun | Yapılacak |
|---|---|
| Yapay zeka yanıtı gecikiyor ya da "yoğun" uyarısı çıkıyor | Ekranın üstünden diğer sağlayıcıya geçin (Gemini ↔ Claude) ve soruyu yeniden gönderin. "Aynı arayüzün iki uygulaması olduğu için tek tıkla geçebiliyoruz" demek iyi bir an. |
| İnternet yok | Yapay zeka adımlarını atlayın; 5. slayttaki gerçek Gemini yanıtını gösterin. Uygulamanın geri kalanı internetsiz çalışır. |
| "Bilgiler güncellenemedi" uyarısı | Veritabanı kapalı: terminalde `docker compose up -d`, sonra ekrandaki **Yenile**. |
| Kasada "Mutfağa gönderilmemiş ürün var" uyarısı | Sipariş ekranına dönüp **Mutfağa gönder**'e basın. |
| Stok yetersiz uyarısı | Başka bir ürün seçin; "stok bitince ürün satılamıyor" diye örnek olarak gösterin. |
| Oturum kapandı | Yönetici hesabıyla yeniden girin; "10 dakika işlem yapılmazsa oturum güvenlik için kapanıyor" deyin. |
