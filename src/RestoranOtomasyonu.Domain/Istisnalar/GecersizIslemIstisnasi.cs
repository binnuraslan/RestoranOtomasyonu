namespace RestoranOtomasyonu.Domain.Istisnalar;

/// <summary>
/// Değerler geçerli olsa bile nesnenin o anki durumunda yapılamayacak bir işlem istendiğinde fırlatılır
/// (kapanmış siparişe ürün eklemek, zaten silinmiş kaydı silmek vb.).
/// </summary>
public class GecersizIslemIstisnasi : IsKuraliIstisnasi
{
    public GecersizIslemIstisnasi(string mesaj)
        : base(mesaj)
    {
    }
}
