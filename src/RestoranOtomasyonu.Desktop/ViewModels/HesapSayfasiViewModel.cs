using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Siparisler;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Bir masanın hesabını değiştiren sayfaların (sipariş ve kasa) ortak temeli. Her işlem sırayla yürür ve
/// başarılı olursa dönen güncel hesap <see cref="Goster"/> ile ekrana yansıtılır.
/// </summary>
public abstract class HesapSayfasiViewModel(SayfaBaglami baglam) : YenilenenSayfaViewModel(baglam)
{
    /// <summary>İşlemden ya da yenilemeden dönen güncel hesabı ekranda gösterir.</summary>
    protected abstract void Goster(SiparisDetayi detay);

    protected Task<bool> IslemAsync(Func<SiparisServisi, Task<SiparisDetayi>> islem, string? basariMesaji = null)
    {
        return IslemAsync<SiparisServisi>(islem, basariMesaji);
    }

    /// <summary>İşlemi sıraya alıp yapar; başarılı olursa dönen hesabı gösterir.</summary>
    protected Task<bool> IslemAsync<TServis>(Func<TServis, Task<SiparisDetayi>> islem, string? basariMesaji = null)
        where TServis : notnull
    {
        return SiradaVeGosterAsync(guncelle => YurutAsync<TServis>(async servis => guncelle(await islem(servis)), basariMesaji));
    }

    /// <summary>Yönetici onayı gerektirebilen işlem (bkz. <see cref="SayfaViewModel.OnayliYurutAsync{TServis}"/>).</summary>
    protected Task<bool> OnayliIslemAsync(
        Yetki gerekenYetki,
        string islemAdi,
        Func<SiparisServisi, YoneticiOnayi?, Task<SiparisDetayi>> islem,
        string? basariMesaji = null)
    {
        return SiradaVeGosterAsync(guncelle => OnayliYurutAsync<SiparisServisi>(
            gerekenYetki,
            islemAdi,
            async (servis, onay) => guncelle(await islem(servis, onay)),
            basariMesaji));
    }

    protected async Task IndirimSorVeUygulaAsync(SiparisDetayi hesap)
    {
        var sonuc = await Baglam.Kaplama.SorAsync(new IndirimKartiViewModel(hesap.MasaAdi, hesap.AraToplam));
        if (sonuc is not null)
        {
            await OnayliIslemAsync(
                Yetki.IptalVeIndirim,
                $"{hesap.MasaAdi} · {Indirim.Olustur(sonuc.Tur, sonuc.Deger).Aciklama}",
                (servis, onay) => servis.IndirimUygulaAsync(hesap.Id, sonuc.Tur, sonuc.Deger, sonuc.Neden, onay),
                "İndirim uygulandı.");
        }
    }

    protected Task IndirimiKaldirAsync(SiparisDetayi hesap)
    {
        return OnayliIslemAsync(
            Yetki.IptalVeIndirim,
            $"{hesap.MasaAdi} · {hesap.IndirimAciklamasi} kaldırılıyor",
            (servis, onay) => servis.IndirimiKaldirAsync(hesap.Id, onay),
            "İndirim kaldırıldı.");
    }

    private Task<bool> SiradaVeGosterAsync(Func<Action<SiparisDetayi>, Task<bool>> islem)
    {
        return SiradaAsync(async () =>
        {
            SiparisDetayi? yeni = null;
            if (!await islem(detay => yeni = detay))
            {
                return false;
            }

            Goster(yeni!);
            return true;
        });
    }
}
