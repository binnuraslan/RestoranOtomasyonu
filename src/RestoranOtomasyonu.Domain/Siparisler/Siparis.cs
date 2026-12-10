using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Odemeler;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Domain.Siparisler;

/// <summary>
/// Bir masanın açılışından hesabın kapanmasına kadar olan siparişi. Kalemlerini, indirimini,
/// ödemelerini ve tutar hesabını kendisi yönetir; kurallara aykırı her işlemi istisnayla reddeder.
/// </summary>
/// <remarks>
/// Aynı masada aynı anda yalnızca bir açık sipariş olabilir; bu kural iş katmanında denetlenir
/// ve veritabanında kısmi benzersiz indeksle (partial unique index) ayrıca güvenceye alınır.
/// </remarks>
public class Siparis : DenetlenebilirVarlik
{
    public const int NotEnUzun = 250;
    public const int NedenEnUzun = 250;
    public const int EnFazlaKisi = 50;

    private readonly List<SiparisKalemi> _kalemler = [];
    private readonly List<Odeme> _odemeler = [];

    private Siparis()
    {
    }

    /// <summary>Masayı açar.</summary>
    /// <exception cref="YetkisizIslemIstisnasi">Personelin sipariş yetkisi yoksa.</exception>
    public Siparis(Masa masa, Personel garson, int kisiSayisi, DateTime acilisZamani)
    {
        garson.YetkiKontrolEt(Yetki.SiparisYonetimi);
        if (masa.SilindiMi)
        {
            throw new GecersizIslemIstisnasi($"{masa} kullanımdan kaldırılmış; sipariş açılamaz.");
        }

        Masa = masa;
        MasaId = masa.Id;
        Garson = garson;
        GarsonId = garson.Id;
        KisiSayisiniDegistir(kisiSayisi);
        AcilisZamani = Kontrol.Utc(acilisZamani, "Açılış zamanı");
        Durum = SiparisDurumu.Acik;
    }

    public int MasaId { get; private set; }

    public Masa Masa { get; private set; } = null!;

    /// <summary>Masayı açan ve siparişten sorumlu personel.</summary>
    public int GarsonId { get; private set; }

    public Personel Garson { get; private set; } = null!;

    public int KisiSayisi { get; private set; }

    public SiparisDurumu Durum { get; private set; }

    public DateTime AcilisZamani { get; private set; }

    /// <summary>Hesabın kapandığı ya da siparişin iptal edildiği an.</summary>
    public DateTime? KapanisZamani { get; private set; }

    /// <summary>
    /// Müşterinin hesabı istediği an; istenmediyse <c>null</c>. Salon planında ve kasada öne çıkarılır.
    /// Siparişe yeni ürün eklenince ya da sipariş kapanınca kendiliğinden kalkar.
    /// </summary>
    public DateTime? HesapIstendiZamani { get; private set; }

    /// <summary>Siparişin geneline ait not (ör. "doğum günü, tatlıya mum").</summary>
    public string? Not { get; private set; }

    public string? IptalNedeni { get; private set; }

    /// <summary>Uygulanan indirimin türü; indirim yoksa <c>null</c>.</summary>
    public IndirimTuru? IndirimTuru { get; private set; }

    /// <summary>Uygulanan indirimin değeri (yüzde ya da TL); indirim yoksa <c>null</c>.</summary>
    public decimal? IndirimDegeri { get; private set; }

    public string? IndirimNedeni { get; private set; }

    public int? IndirimUygulayanId { get; private set; }

    public Personel? IndirimUygulayan { get; private set; }

    public IReadOnlyCollection<SiparisKalemi> Kalemler => _kalemler.AsReadOnly();

    /// <summary>Siparişe alınan ödemeler (hesap bölündüyse birden çok).</summary>
    public IReadOnlyCollection<Odeme> Odemeler => _odemeler.AsReadOnly();

    public bool AcikMi => Durum == SiparisDurumu.Acik;

    public bool HesapIstendiMi => HesapIstendiZamani is not null;

    /// <summary>Saklanan tür ve değerden kurulan indirim nesnesi; indirim yoksa <c>null</c>.</summary>
    public Indirim? Indirim =>
        IndirimTuru is { } tur && IndirimDegeri is { } deger ? Siparisler.Indirim.Olustur(tur, deger) : null;

    /// <summary>İptal edilmemiş kalemlerin toplamı.</summary>
    public Para AraToplam => Para.Topla(_kalemler.Where(k => !k.IptalEdildiMi).Select(k => k.Tutar));

    public Para IndirimTutari => Indirim?.Hesapla(AraToplam) ?? Para.Sifir;

    /// <summary>Müşterinin ödeyeceği tutar: ara toplam eksi indirim.</summary>
    public Para ToplamTutar => AraToplam - IndirimTutari;

    public Para OdenenTutar => Para.Topla(_odemeler.Select(o => o.Tutar));

    /// <summary>Hesaptan ödenmesi kalan tutar. Kurallar gereği hiçbir zaman eksiye düşmez.</summary>
    public Para KalanTutar => ToplamTutar - OdenenTutar;

    /// <summary>Henüz mutfağa gönderilmemiş kalem var mı?</summary>
    public bool GonderilmemisKalemVarMi => _kalemler.Exists(k => k.BeklemedeMi);

    /// <summary>
    /// Ürünü siparişe ekler. Aynı ürün aynı notla zaten gönderilmemiş bekliyorsa yeni satır açmak
    /// yerine adedini artırır (garson ürüne iki kez dokunduğunda tek satırda "2 ×" görünür).
    /// </summary>
    /// <exception cref="GecersizIslemIstisnasi">Sipariş açık değilse ya da ürün satışta değilse.</exception>
    public SiparisKalemi KalemEkle(Urun urun, int adet, DateTime zaman, string? not = null)
    {
        AcikOlmali();
        if (!urun.SiparisVerilebilirMi)
        {
            throw new GecersizIslemIstisnasi($"{urun.Ad} şu an satışta değil.");
        }

        var temizNot = Kontrol.IstegeBagliMetin(not, "Not", SiparisKalemi.NotEnUzun);
        var kalem = _kalemler.Find(k => k.BeklemedeMi && k.Urun.AyniKayitMi(urun) && k.Not == temizNot);
        if (kalem is not null)
        {
            kalem.AdetDegistir(kalem.Adet + Kontrol.Pozitif(adet, "Adet"));
        }
        else
        {
            kalem = new SiparisKalemi(urun, adet, temizNot, zaman);
            _kalemler.Add(kalem);
        }

        // Müşteri sipariş vermeyi sürdürüyor; hesap isteği geçerliliğini yitirir.
        HesapIstendiZamani = null;
        return kalem;
    }

    /// <summary>
    /// Henüz mutfağa gönderilmemiş kalemin notunu değiştirir. Aynı ürün, aynı fiyat ve yeni notla bekleyen
    /// başka bir satır varsa iki satır birleşir (<see cref="KalemEkle"/> ile aynı kural).
    /// </summary>
    /// <exception cref="GecersizIslemIstisnasi">Kalem mutfağa gönderilmişse.</exception>
    public void KalemNotunuDegistir(SiparisKalemi kalem, string? not)
    {
        AcikOlmali();
        BekleyenKalemOlmali(kalem, "notu değiştirilemez");
        var temizNot = Kontrol.IstegeBagliMetin(not, "Not", SiparisKalemi.NotEnUzun);

        var ayni = _kalemler.Find(k => k != kalem
            && k.BeklemedeMi
            && k.Urun.AyniKayitMi(kalem.Urun)
            && k.BirimFiyat == kalem.BirimFiyat
            && k.Not == temizNot);
        if (ayni is null)
        {
            kalem.NotDegistir(temizNot);
            return;
        }

        ayni.AdetDegistir(ayni.Adet + kalem.Adet);
        _kalemler.Remove(kalem);
    }

    /// <exception cref="GecersizIslemIstisnasi">Kalem mutfağa gönderilmişse.</exception>
    public void KalemAdediniDegistir(SiparisKalemi kalem, int yeniAdet)
    {
        AcikOlmali();
        BekleyenKalemOlmali(kalem, "adedi değiştirilemez");
        var yeniTutar = kalem.BirimFiyat * Kontrol.Aralikta(yeniAdet, 1, SiparisKalemi.EnFazlaAdet, "Adet");
        AlinanOdemeKorunmali(AraToplam - kalem.Tutar + yeniTutar, Indirim);
        kalem.AdetDegistir(yeniAdet);
    }

    /// <summary>Henüz mutfağa gönderilmemiş kalemi siparişten tamamen çıkarır (yetki gerekmez).</summary>
    /// <exception cref="GecersizIslemIstisnasi">Kalem mutfağa gönderilmişse; bu durumda iptal edilmelidir.</exception>
    public void KalemCikar(SiparisKalemi kalem)
    {
        AcikOlmali();
        BekleyenKalemOlmali(kalem, "siparişten çıkarılamaz");
        AlinanOdemeKorunmali(AraToplam - kalem.Tutar, Indirim);
        _kalemler.Remove(kalem);
    }

    /// <summary>
    /// Bekleyen tüm kalemleri mutfağa gönderir ve reçetelerindeki malzemeleri stoktan düşer.
    /// </summary>
    /// <remarks>
    /// İşlem bölünmezdir: önce tüm kalemlerin toplam malzeme ihtiyacı hesaplanıp stokla karşılaştırılır,
    /// herhangi bir malzeme yetmezse hiçbir kalem gönderilmez ve hiçbir stok düşülmez.
    /// Çağırmadan önce kalemlerin ürünleri, reçeteleri ve malzemeleri yüklenmiş olmalıdır.
    /// </remarks>
    /// <returns>Mutfağa gönderilen kalemler.</returns>
    /// <exception cref="GecersizIslemIstisnasi">Gönderilecek kalem yoksa.</exception>
    /// <exception cref="StokYetersizIstisnasi">Herhangi bir malzeme yetmiyorsa.</exception>
    public IReadOnlyList<SiparisKalemi> MutfagaGonder(DateTime zaman)
    {
        AcikOlmali();
        var gonderilecekler = _kalemler.Where(k => k.BeklemedeMi).ToList();
        if (gonderilecekler.Count == 0)
        {
            throw new GecersizIslemIstisnasi("Mutfağa gönderilecek yeni kalem yok.");
        }

        var toplamIhtiyac = new Dictionary<Malzeme, decimal>();
        foreach (var kalem in gonderilecekler)
        {
            foreach (var (malzeme, miktar) in kalem.Urun.MalzemeIhtiyaci(kalem.Adet))
            {
                toplamIhtiyac[malzeme] = toplamIhtiyac.GetValueOrDefault(malzeme) + miktar;
            }
        }

        var eksik = toplamIhtiyac.FirstOrDefault(ihtiyac => !ihtiyac.Key.YeterliMi(ihtiyac.Value));
        if (eksik.Key is not null)
        {
            throw new StokYetersizIstisnasi(eksik.Key, eksik.Value);
        }

        foreach (var kalem in gonderilecekler)
        {
            foreach (var (malzeme, miktar) in kalem.Urun.MalzemeIhtiyaci(kalem.Adet))
            {
                malzeme.Tuket(miktar, zaman, $"{Masa} – {kalem}", kalem);
            }

            kalem.MutfagaGonder(zaman);
        }

        return gonderilecekler;
    }

    /// <summary>
    /// Mutfağa gönderilmiş bir kalemi yönetici onayıyla iptal eder. Kullanılan malzeme stoğa geri
    /// dönmez; iptal edilen kalemin tüketim hareketleri raporlarda fire olarak sayılır.
    /// </summary>
    /// <exception cref="YetkisizIslemIstisnasi">Onaylayanın iptal yetkisi yoksa.</exception>
    /// <exception cref="GecersizIslemIstisnasi">Kalem henüz gönderilmemişse (bu durumda <see cref="KalemCikar"/> kullanılır).</exception>
    /// <exception cref="OdemeTutariAsildiIstisnasi">İptal, hesabı alınmış ödemenin altına düşürecekse.</exception>
    public void GonderilmisKalemiIptalEt(SiparisKalemi kalem, Personel onaylayan, string neden)
    {
        AcikOlmali();
        onaylayan.YetkiKontrolEt(Yetki.IptalVeIndirim);
        KalemBuSipariseAitOlmali(kalem);
        if (kalem.BeklemedeMi)
        {
            throw new GecersizIslemIstisnasi($"{kalem} henüz mutfağa gönderilmedi; iptal etmek yerine siparişten çıkarın.");
        }

        if (kalem.IptalEdildiMi)
        {
            throw new GecersizIslemIstisnasi($"{kalem} zaten iptal edilmiş.");
        }

        AlinanOdemeKorunmali(AraToplam - kalem.Tutar, Indirim);
        kalem.IptalEt(neden);
    }

    /// <summary>Müşteri hesabı istedi; masa salon planında ve kasada öne çıkar.</summary>
    /// <exception cref="GecersizIslemIstisnasi">
    /// Hesap zaten istenmişse, mutfağa gönderilmemiş kalem varsa ya da siparişte geçerli kalem yoksa.
    /// </exception>
    public void HesapIste(DateTime zaman)
    {
        AcikOlmali();
        if (HesapIstendiMi)
        {
            throw new GecersizIslemIstisnasi($"{Masa} için hesap zaten istendi.");
        }

        KapanabilirOlmali();
        HesapIstendiZamani = Kontrol.Utc(zaman, "Hesap isteme zamanı");
    }

    /// <summary>Yanlışlıkla işaretlenen hesap isteğini geri alır.</summary>
    /// <exception cref="GecersizIslemIstisnasi">Hesap istenmemişse.</exception>
    public void HesapIsteginiGeriAl()
    {
        AcikOlmali();
        if (!HesapIstendiMi)
        {
            throw new GecersizIslemIstisnasi($"{Masa} için geri alınacak bir hesap isteği yok.");
        }

        HesapIstendiZamani = null;
    }

    /// <summary>Siparişe yönetici onayıyla indirim uygular; önceki indirimin yerine geçer.</summary>
    /// <exception cref="YetkisizIslemIstisnasi">Uygulayanın indirim yetkisi yoksa.</exception>
    /// <exception cref="OdemeTutariAsildiIstisnasi">İndirim, hesabı alınmış ödemenin altına düşürecekse.</exception>
    public void IndirimUygula(Indirim indirim, Personel uygulayan, string neden)
    {
        AcikOlmali();
        uygulayan.YetkiKontrolEt(Yetki.IptalVeIndirim);
        var temizNeden = Kontrol.Metin(neden, "İndirim nedeni", NedenEnUzun);
        AlinanOdemeKorunmali(AraToplam, indirim);

        IndirimTuru = indirim.Tur;
        IndirimDegeri = indirim.Deger;
        IndirimNedeni = temizNeden;
        IndirimUygulayan = uygulayan;
        IndirimUygulayanId = uygulayan.Id;
    }

    /// <exception cref="GecersizIslemIstisnasi">Siparişte indirim yoksa.</exception>
    public void IndirimiKaldir(Personel kaldiran)
    {
        AcikOlmali();
        kaldiran.YetkiKontrolEt(Yetki.IptalVeIndirim);
        if (IndirimTuru is null)
        {
            throw new GecersizIslemIstisnasi("Siparişte kaldırılacak bir indirim yok.");
        }

        IndirimTuru = null;
        IndirimDegeri = null;
        IndirimNedeni = null;
        IndirimUygulayan = null;
        IndirimUygulayanId = null;
    }

    /// <summary>
    /// Siparişin tamamını yönetici onayıyla iptal eder: gönderilmemiş kalemler çıkarılır,
    /// gönderilmiş olanlar iptal edilir ve masa boşalır.
    /// </summary>
    /// <exception cref="GecersizIslemIstisnasi">Siparişe ödeme alınmışsa.</exception>
    public void IptalEt(Personel onaylayan, string neden, DateTime zaman)
    {
        AcikOlmali();
        onaylayan.YetkiKontrolEt(Yetki.IptalVeIndirim);
        if (_odemeler.Count > 0)
        {
            throw new GecersizIslemIstisnasi($"Siparişe {OdenenTutar} ödeme alınmış; ödeme alınmış sipariş iptal edilemez.");
        }

        var temizNeden = Kontrol.Metin(neden, "İptal nedeni", NedenEnUzun);
        var kapanis = Kontrol.Utc(zaman, "İptal zamanı");

        _kalemler.RemoveAll(k => k.BeklemedeMi);
        foreach (var kalem in _kalemler.Where(k => !k.IptalEdildiMi))
        {
            kalem.IptalEt(temizNeden);
        }

        IptalNedeni = temizNeden;
        Bitir(SiparisDurumu.IptalEdildi, kapanis);
    }

    /// <summary>
    /// Ödeme alır. Ödemeden sonra kalan tutar sıfırlanırsa sipariş otomatik kapanır ve masa boşalır.
    /// </summary>
    /// <exception cref="OdemeTutariAsildiIstisnasi">Ödeme kalan tutardan fazlaysa.</exception>
    /// <exception cref="GecersizIslemIstisnasi">
    /// Hesabı kapatacak ödeme alınırken henüz mutfağa gönderilmemiş kalem varsa.
    /// </exception>
    public void OdemeAl(Odeme odeme)
    {
        AcikOlmali();
        if (odeme.Tutar > KalanTutar)
        {
            throw OdemeTutariAsildiIstisnasi.FazlaOdeme(odeme.Tutar, KalanTutar);
        }

        if (odeme.Tutar == KalanTutar)
        {
            KapanabilirOlmali();
        }

        _odemeler.Add(odeme);
        if (KalanTutar.SifirMi)
        {
            Bitir(SiparisDurumu.Kapandi, odeme.Zaman);
        }
    }

    /// <summary>
    /// Ödenecek bir şey kalmamış siparişi (ör. %100 indirimle ikram edilen) ödeme almadan kapatır.
    /// </summary>
    /// <exception cref="GecersizIslemIstisnasi">Kalan tutar varsa ya da kapatılacak kalem yoksa.</exception>
    public void OdemesizKapat(Personel kapatan, DateTime zaman)
    {
        AcikOlmali();
        kapatan.YetkiKontrolEt(Yetki.OdemeAlma);
        if (!KalanTutar.SifirMi)
        {
            throw new GecersizIslemIstisnasi($"Siparişin {KalanTutar} ödenmemiş tutarı var.");
        }

        KapanabilirOlmali();
        Bitir(SiparisDurumu.Kapandi, Kontrol.Utc(zaman, "Kapanış zamanı"));
    }

    /// <summary>
    /// Siparişi başka bir masaya taşır. Hedef masanın boş olduğu iş katmanında denetlenir.
    /// </summary>
    public void MasaDegistir(Masa yeniMasa)
    {
        AcikOlmali();
        if (yeniMasa.AyniKayitMi(Masa))
        {
            throw new GecersizIslemIstisnasi($"Sipariş zaten {Masa} üzerinde.");
        }

        if (yeniMasa.SilindiMi)
        {
            throw new GecersizIslemIstisnasi($"{yeniMasa} kullanımdan kaldırılmış.");
        }

        Masa = yeniMasa;
        MasaId = yeniMasa.Id;
    }

    /// <summary>Masayı (siparişin sorumluluğunu) başka bir garsona devreder.</summary>
    /// <exception cref="YetkisizIslemIstisnasi">Devredenin masa devri yetkisi ya da yeni garsonun sipariş yetkisi yoksa.</exception>
    /// <exception cref="GecersizIslemIstisnasi">Masa zaten o garsondaysa.</exception>
    public void GarsonDegistir(Personel yeniGarson, Personel devreden)
    {
        AcikOlmali();
        devreden.YetkiKontrolEt(Yetki.MasaDevri);
        yeniGarson.YetkiKontrolEt(Yetki.SiparisYonetimi);
        if (yeniGarson.AyniKayitMi(Garson))
        {
            throw new GecersizIslemIstisnasi($"{Masa} zaten {yeniGarson.AdSoyad} üzerinde.");
        }

        Garson = yeniGarson;
        GarsonId = yeniGarson.Id;
    }

    public void KisiSayisiniDegistir(int kisiSayisi)
    {
        KisiSayisi = Kontrol.Aralikta(kisiSayisi, 1, EnFazlaKisi, "Kişi sayısı");
    }

    public void NotGuncelle(string? not)
    {
        Not = Kontrol.IstegeBagliMetin(not, "Not", NotEnUzun);
    }

    public override string ToString()
    {
        return $"{Masa} siparişi ({Durum.GorunenAd()})";
    }

    private void AcikOlmali()
    {
        if (!AcikMi)
        {
            throw new GecersizIslemIstisnasi($"Sipariş açık değil ({Durum.GorunenAd()}); değişiklik yapılamaz.");
        }
    }

    /// <summary>Siparişi kapatır ya da iptal eder; masa boşalır.</summary>
    private void Bitir(SiparisDurumu durum, DateTime zaman)
    {
        Durum = durum;
        KapanisZamani = zaman;
        HesapIstendiZamani = null;
    }

    private void KapanabilirOlmali()
    {
        if (GonderilmemisKalemVarMi)
        {
            throw new GecersizIslemIstisnasi("Mutfağa gönderilmemiş kalemler var; hesabı kapatmadan önce gönderin ya da çıkarın.");
        }

        if (!_kalemler.Exists(k => !k.IptalEdildiMi))
        {
            throw new GecersizIslemIstisnasi("Siparişte geçerli kalem yok; boş sipariş kapatılamaz, iptal edilmelidir.");
        }
    }

    /// <summary>Bir değişikliğin, hesabı daha önce alınmış ödemelerin altına düşürmesini engeller.</summary>
    private void AlinanOdemeKorunmali(Para yeniAraToplam, Indirim? indirim)
    {
        var yeniToplam = yeniAraToplam - (indirim?.Hesapla(yeniAraToplam) ?? Para.Sifir);
        if (yeniToplam < OdenenTutar)
        {
            throw OdemeTutariAsildiIstisnasi.OdenenAltinaDusme(yeniToplam, OdenenTutar);
        }
    }

    private void KalemBuSipariseAitOlmali(SiparisKalemi kalem)
    {
        if (!_kalemler.Contains(kalem))
        {
            throw new GecersizIslemIstisnasi($"{kalem} bu siparişe ait değil.");
        }
    }

    private void BekleyenKalemOlmali(SiparisKalemi kalem, string islem)
    {
        KalemBuSipariseAitOlmali(kalem);
        if (!kalem.BeklemedeMi)
        {
            throw new GecersizIslemIstisnasi($"{kalem} mutfağa gönderildiği için {islem}; yönetici onayıyla iptal edilmelidir.");
        }
    }
}
