using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.DataAccess.OrnekVeri;

/// <summary>Örnek veri için bir malzemenin tanımı.</summary>
/// <param name="GunlukHedef">Günlük teslimatla stoğun tamamlandığı miktar.</param>
internal sealed record MalzemeTanimi(string Ad, OlcuBirimi Birim, decimal KritikSeviye, decimal GunlukHedef, string Tedarikci);

/// <summary>Örnek veri için bir ürünün tanımı.</summary>
/// <param name="Populerlik">Simülasyonda seçilme ağırlığı (büyük olan daha sık sipariş edilir).</param>
internal sealed record UrunTanimi(
    string Kategori,
    string Ad,
    decimal Fiyat,
    int HazirlamaDakika,
    string Aciklama,
    string[] Alerjenler,
    (string Malzeme, decimal Miktar)[] Recete,
    int Populerlik);

/// <summary>
/// "Ruh-i Revan" restoranının Türk mutfağı menüsü: kategoriler, ürünler, reçeteler, malzemeler,
/// tedarikçiler ve alerjenler. Reçete miktarları bir porsiyon içindir.
/// </summary>
internal static class OrnekMenu
{
    public const string RestoranAdi = "Ruh-i Revan";

    /// <summary>Avrupa Birliği'nin etiketlenmesini zorunlu tuttuğu 14 alerjen.</summary>
    public static readonly string[] Alerjenler =
    [
        "Gluten", "Kabuklular", "Yumurta", "Balık", "Yer fıstığı", "Soya", "Süt",
        "Kabuklu yemişler", "Kereviz", "Hardal", "Susam", "Sülfitler", "Acı bakla", "Yumuşakçalar",
    ];

    public static readonly (string Ad, string Yetkili, string Telefon, string Eposta)[] Tedarikciler =
    [
        ("Anadolu Et ve Tavuk", "Hakan Demirci", "0212 444 10 20", "siparis@anadoluet.example"),
        ("Yeşil Hal Sebze Meyve", "Murat Yıldız", "0212 444 30 40", "satis@yesilhal.example"),
        ("Ege Süt Ürünleri", "Selin Aksoy", "0232 444 50 60", "bayi@egesut.example"),
        ("Toros Kuru Gıda", "Emre Kaplan", "0324 444 70 80", "siparis@toroskurugida.example"),
        ("Berk İçecek Dağıtım", "Deniz Berk", "0216 444 90 10", "dagitim@berkicecek.example"),
    ];

    public static readonly (string Ad, string Aciklama)[] Kategoriler =
    [
        ("Çorbalar", "Günün çorbaları"),
        ("Mezeler ve Salatalar", "Soğuk mezeler ve mevsim salataları"),
        ("Kebap ve Izgaralar", "Ocakbaşında, mangal ateşinde"),
        ("Pide ve Lahmacun", "Taş fırından"),
        ("Tatlılar", "Geleneksel Türk tatlıları"),
        ("İçecekler", "Soğuk ve sıcak içecekler"),
    ];

    private const string Et = "Anadolu Et ve Tavuk";
    private const string Hal = "Yeşil Hal Sebze Meyve";
    private const string SutUrunleri = "Ege Süt Ürünleri";
    private const string KuruGida = "Toros Kuru Gıda";
    private const string Icecek = "Berk İçecek Dağıtım";

    public static readonly MalzemeTanimi[] Malzemeler =
    [
        new("Kuzu kıyma", OlcuBirimi.Gram, 4000, 12000, Et),
        new("Dana kıyma", OlcuBirimi.Gram, 4000, 12000, Et),
        new("Kuzu şişlik", OlcuBirimi.Gram, 3000, 8000, Et),
        new("Kuzu pirzola", OlcuBirimi.Gram, 2000, 5000, Et),
        new("Tavuk göğüs", OlcuBirimi.Gram, 3000, 9000, Et),
        new("Tavuk kanat", OlcuBirimi.Gram, 2000, 6000, Et),
        new("Domates", OlcuBirimi.Gram, 5000, 15000, Hal),
        new("Soğan", OlcuBirimi.Gram, 3000, 8000, Hal),
        new("Sivri biber", OlcuBirimi.Gram, 2000, 6000, Hal),
        new("Salatalık", OlcuBirimi.Gram, 2000, 5000, Hal),
        new("Patlıcan", OlcuBirimi.Gram, 2000, 5000, Hal),
        new("Maydanoz", OlcuBirimi.Gram, 300, 1000, Hal),
        new("Sarımsak", OlcuBirimi.Gram, 200, 600, Hal),
        new("Limon", OlcuBirimi.Adet, 20, 60, Hal),
        new("Yoğurt", OlcuBirimi.Gram, 4000, 12000, SutUrunleri),
        new("Süt", OlcuBirimi.Mililitre, 3000, 8000, SutUrunleri),
        new("Tereyağı", OlcuBirimi.Gram, 1500, 4000, SutUrunleri),
        new("Kaşar peyniri", OlcuBirimi.Gram, 2000, 5000, SutUrunleri),
        new("Künefe peyniri", OlcuBirimi.Gram, 1500, 4000, SutUrunleri),
        new("Kaymak", OlcuBirimi.Gram, 500, 1500, SutUrunleri),
        new("Yumurta", OlcuBirimi.Adet, 30, 90, SutUrunleri),
        new("Un", OlcuBirimi.Gram, 8000, 25000, KuruGida),
        new("Lavaş", OlcuBirimi.Adet, 40, 120, KuruGida),
        new("Yufka", OlcuBirimi.Gram, 1500, 4000, KuruGida),
        new("Kadayıf", OlcuBirimi.Gram, 1500, 4000, KuruGida),
        new("Kırmızı mercimek", OlcuBirimi.Gram, 2000, 5000, KuruGida),
        new("Nohut", OlcuBirimi.Gram, 1500, 4000, KuruGida),
        new("Pirinç", OlcuBirimi.Gram, 4000, 10000, KuruGida),
        new("Bulgur", OlcuBirimi.Gram, 2000, 5000, KuruGida),
        new("Şehriye", OlcuBirimi.Gram, 500, 1500, KuruGida),
        new("Tahin", OlcuBirimi.Gram, 800, 2000, KuruGida),
        new("Zeytinyağı", OlcuBirimi.Mililitre, 2000, 5000, KuruGida),
        new("Pul biber", OlcuBirimi.Gram, 200, 600, KuruGida),
        new("Şeker", OlcuBirimi.Gram, 3000, 8000, KuruGida),
        new("Antep fıstığı", OlcuBirimi.Gram, 1000, 3000, KuruGida),
        new("Çay", OlcuBirimi.Gram, 500, 1500, KuruGida),
        new("Türk kahvesi", OlcuBirimi.Gram, 300, 800, KuruGida),
        new("Ayran", OlcuBirimi.Adet, 40, 120, Icecek),
        new("Kola", OlcuBirimi.Adet, 30, 90, Icecek),
        new("Şalgam suyu", OlcuBirimi.Adet, 20, 60, Icecek),
        new("Su", OlcuBirimi.Adet, 50, 150, Icecek),
        new("Maden suyu", OlcuBirimi.Adet, 30, 90, Icecek),
    ];

    public static readonly UrunTanimi[] Urunler =
    [
        // Çorbalar
        new("Çorbalar", "Mercimek Çorbası", 120, 5, "Tereyağlı, limonla", ["Gluten", "Süt"],
            [("Kırmızı mercimek", 60), ("Soğan", 20), ("Tereyağı", 10), ("Un", 5), ("Limon", 0.25m)], 9),
        new("Çorbalar", "Ezogelin Çorbası", 120, 5, "Bulgurlu, naneli", ["Gluten"],
            [("Kırmızı mercimek", 50), ("Bulgur", 15), ("Pirinç", 10), ("Soğan", 20), ("Pul biber", 2)], 6),
        new("Çorbalar", "Yayla Çorbası", 130, 5, "Yoğurtlu, naneli", ["Gluten", "Süt", "Yumurta"],
            [("Yoğurt", 100), ("Pirinç", 20), ("Yumurta", 0.25m), ("Un", 5)], 4),
        new("Çorbalar", "Tavuk Suyu Çorbası", 130, 5, "Şehriyeli", ["Gluten"],
            [("Tavuk göğüs", 40), ("Şehriye", 20), ("Limon", 0.25m)], 4),

        // Mezeler ve salatalar
        new("Mezeler ve Salatalar", "Humus", 140, 5, "Tahinli nohut ezmesi", ["Susam"],
            [("Nohut", 80), ("Tahin", 20), ("Zeytinyağı", 10), ("Limon", 0.25m), ("Sarımsak", 3)], 5),
        new("Mezeler ve Salatalar", "Haydari", 120, 5, "Süzme yoğurt, sarımsak, nane", ["Süt"],
            [("Yoğurt", 120), ("Sarımsak", 3), ("Zeytinyağı", 5)], 5),
        new("Mezeler ve Salatalar", "Acılı Ezme", 110, 5, "Domates, biber, nar ekşisi", [],
            [("Domates", 80), ("Soğan", 20), ("Sivri biber", 20), ("Maydanoz", 5), ("Pul biber", 2), ("Zeytinyağı", 10)], 7),
        new("Mezeler ve Salatalar", "Babagannuş", 140, 8, "Közlenmiş patlıcan, tahin", ["Susam"],
            [("Patlıcan", 150), ("Tahin", 15), ("Sarımsak", 3), ("Zeytinyağı", 10)], 4),
        new("Mezeler ve Salatalar", "Çoban Salata", 150, 7, "Domates, salatalık, biber, soğan", [],
            [("Domates", 120), ("Salatalık", 80), ("Soğan", 30), ("Sivri biber", 20), ("Maydanoz", 5), ("Zeytinyağı", 15), ("Limon", 0.25m)], 8),

        // Kebap ve ızgaralar
        new("Kebap ve Izgaralar", "Adana Kebap", 420, 20, "Acılı kuzu kıyma, lavaş, közlenmiş domates ve biber", ["Gluten"],
            [("Kuzu kıyma", 180), ("Lavaş", 1), ("Domates", 50), ("Sivri biber", 30), ("Soğan", 30), ("Pul biber", 3)], 12),
        new("Kebap ve Izgaralar", "Urfa Kebap", 420, 20, "Acısız kuzu kıyma, lavaş", ["Gluten"],
            [("Kuzu kıyma", 180), ("Lavaş", 1), ("Domates", 50), ("Sivri biber", 30), ("Soğan", 30)], 7),
        new("Kebap ve Izgaralar", "Kuzu Şiş", 480, 20, "Pilav ve közle", ["Gluten", "Süt"],
            [("Kuzu şişlik", 200), ("Lavaş", 1), ("Domates", 50), ("Sivri biber", 30), ("Pirinç", 70), ("Tereyağı", 10)], 8),
        new("Kebap ve Izgaralar", "Tavuk Şiş", 340, 18, "Marine tavuk göğsü, pilav", ["Gluten", "Süt"],
            [("Tavuk göğüs", 200), ("Lavaş", 1), ("Domates", 40), ("Pirinç", 70), ("Tereyağı", 10)], 10),
        new("Kebap ve Izgaralar", "Izgara Köfte", 360, 18, "Pilav ve piyaz ile", ["Gluten", "Yumurta", "Süt"],
            [("Dana kıyma", 180), ("Soğan", 20), ("Yumurta", 0.2m), ("Un", 10), ("Pirinç", 70), ("Tereyağı", 10)], 9),
        new("Kebap ve Izgaralar", "Kuzu Pirzola", 620, 22, "Dört parça, közle", [],
            [("Kuzu pirzola", 250), ("Domates", 50), ("Sivri biber", 30), ("Pirinç", 70)], 4),
        new("Kebap ve Izgaralar", "Beyti Sarma", 460, 22, "Lavaşa sarılı, yoğurt ve tereyağlı sos", ["Gluten", "Süt"],
            [("Dana kıyma", 160), ("Lavaş", 1), ("Yoğurt", 80), ("Tereyağı", 15), ("Domates", 60)], 6),
        new("Kebap ve Izgaralar", "İskender", 470, 15, "Pide üzerinde, yoğurt ve kızgın tereyağı", ["Gluten", "Süt"],
            [("Dana kıyma", 170), ("Un", 80), ("Yoğurt", 100), ("Tereyağı", 25), ("Domates", 60)], 9),
        new("Kebap ve Izgaralar", "Tavuk Kanat", 300, 18, "Acılı marine, bulgur pilavı", ["Gluten"],
            [("Tavuk kanat", 300), ("Pul biber", 3), ("Bulgur", 70)], 5),

        // Pide ve lahmacun
        new("Pide ve Lahmacun", "Kıymalı Pide", 260, 15, "Taş fırında", ["Gluten"],
            [("Un", 200), ("Dana kıyma", 100), ("Soğan", 30), ("Domates", 30), ("Sivri biber", 20)], 7),
        new("Pide ve Lahmacun", "Kaşarlı Pide", 240, 12, "Tereyağlı", ["Gluten", "Süt"],
            [("Un", 200), ("Kaşar peyniri", 120), ("Tereyağı", 10)], 5),
        new("Pide ve Lahmacun", "Karışık Pide", 300, 15, "Kıyma, kaşar ve yumurta", ["Gluten", "Süt", "Yumurta"],
            [("Un", 200), ("Dana kıyma", 70), ("Kaşar peyniri", 70), ("Yumurta", 1), ("Domates", 30)], 5),
        new("Pide ve Lahmacun", "Lahmacun", 110, 10, "Bol yeşillikle", ["Gluten"],
            [("Un", 100), ("Kuzu kıyma", 50), ("Domates", 30), ("Soğan", 20), ("Maydanoz", 5), ("Pul biber", 2)], 10),

        // Tatlılar
        new("Tatlılar", "Künefe", 260, 15, "Antep fıstıklı, sıcak servis", ["Gluten", "Süt", "Kabuklu yemişler"],
            [("Kadayıf", 80), ("Künefe peyniri", 100), ("Tereyağı", 30), ("Şeker", 60), ("Antep fıstığı", 10)], 8),
        new("Tatlılar", "Fıstıklı Baklava", 320, 3, "Dört dilim", ["Gluten", "Süt", "Kabuklu yemişler"],
            [("Yufka", 80), ("Tereyağı", 40), ("Antep fıstığı", 50), ("Şeker", 60)], 6),
        new("Tatlılar", "Fırın Sütlaç", 140, 3, "Fırında karamelize", ["Süt"],
            [("Süt", 200), ("Pirinç", 25), ("Şeker", 40)], 5),
        new("Tatlılar", "Katmer", 280, 12, "Kaymaklı, fıstıklı", ["Gluten", "Süt", "Kabuklu yemişler"],
            [("Yufka", 60), ("Kaymak", 40), ("Antep fıstığı", 40), ("Şeker", 30), ("Tereyağı", 20)], 4),

        // İçecekler
        new("İçecekler", "Ayran", 50, 1, "Yayık ayranı", ["Süt"], [("Ayran", 1)], 14),
        new("İçecekler", "Kola", 70, 1, "33 cl", [], [("Kola", 1)], 8),
        new("İçecekler", "Şalgam Suyu", 60, 1, "Acılı ya da acısız", [], [("Şalgam suyu", 1)], 6),
        new("İçecekler", "Su", 25, 1, "50 cl", [], [("Su", 1)], 9),
        new("İçecekler", "Maden Suyu", 40, 1, "Sade", [], [("Maden suyu", 1)], 5),
        new("İçecekler", "Çay", 30, 2, "İnce belli bardakta", [], [("Çay", 5), ("Şeker", 10)], 12),
        new("İçecekler", "Türk Kahvesi", 90, 5, "Lokum ile", [], [("Türk kahvesi", 7), ("Şeker", 5)], 6),
    ];
}
