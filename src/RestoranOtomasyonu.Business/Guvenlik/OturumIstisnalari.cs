using RestoranOtomasyonu.Domain.Istisnalar;

namespace RestoranOtomasyonu.Business.Guvenlik;

/// <summary>Giriş ya da yönetici onayı sırasında kimlik doğrulanamadı (hatalı parola, kilit, pasif hesap).</summary>
public class GirisBasarisizIstisnasi(string mesaj) : IsKuraliIstisnasi(mesaj);

/// <summary>
/// İşlem için oturum gerekiyor ama oturum yok ya da kapandı (zaman aşımı, hesabın pasifleştirilmesi).
/// Arayüz bu istisnada giriş ekranına döner.
/// </summary>
public class OturumGerekliIstisnasi(string mesaj) : IsKuraliIstisnasi(mesaj);

/// <summary>
/// Personelin parolası yönetici tarafından belirlenmiş; kendi parolasını belirleyene kadar işlem yapamaz.
/// Arayüz bu istisnada parola değiştirme ekranını açar.
/// </summary>
public class ParolaDegistirilmeliIstisnasi()
    : IsKuraliIstisnasi("Devam etmeden önce kendi parolanızı belirlemelisiniz.");
