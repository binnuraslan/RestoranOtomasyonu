namespace RestoranOtomasyonu.Domain.Veri;

/// <summary>
/// Boş veritabanını demo ve raporlar için gerçekçi örnek veriyle (menü, personel, masalar,
/// yaklaşık üç aylık sipariş, ödeme, stok ve rezervasyon geçmişi) doldurur.
/// </summary>
public interface IOrnekVeriYukleyici
{
    /// <param name="parolaOzetiUret">Her örnek personel için örnek parolanın yeni bir özetini üretir.</param>
    /// <param name="ilerleme">Uzun süren yükleme sırasında arayüze ilerleme bildirmek için (isteğe bağlı).</param>
    Task YukleAsync(Func<string> parolaOzetiUret, IProgress<OrnekVeriIlerlemesi>? ilerleme = null, CancellationToken iptal = default);
}

/// <summary>Örnek veri yüklemesinin o anki durumu.</summary>
/// <param name="Yuzde">0–100 arası tamamlanma oranı.</param>
/// <param name="Asama">Kullanıcıya gösterilecek açıklama (ör. "Siparişler oluşturuluyor: 12 Eylül").</param>
public sealed record OrnekVeriIlerlemesi(int Yuzde, string Asama);
