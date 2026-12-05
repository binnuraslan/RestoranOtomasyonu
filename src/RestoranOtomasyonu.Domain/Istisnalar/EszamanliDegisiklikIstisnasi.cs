namespace RestoranOtomasyonu.Domain.Istisnalar;

/// <summary>
/// Kaydedilmek istenen kayıt, okunduktan sonra başka bir kullanıcı tarafından değiştirildiğinde fırlatılır
/// (iyimser eşzamanlılık denetimi). Örneğin iki kasiyer aynı hesaba aynı anda ödeme almaya çalışırsa
/// ikincisi bu hatayı alır ve güncel hesabı görerek işlemi yeniden dener.
/// </summary>
public class EszamanliDegisiklikIstisnasi : IsKuraliIstisnasi
{
    public EszamanliDegisiklikIstisnasi(Exception icHata)
        : base("Kayıt siz işlem yaparken başka bir kullanıcı tarafından değiştirildi. Lütfen ekranı yenileyip tekrar deneyin.", icHata)
    {
    }
}
