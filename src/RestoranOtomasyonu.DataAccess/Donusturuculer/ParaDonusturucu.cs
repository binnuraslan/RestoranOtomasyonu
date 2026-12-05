using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.DataAccess.Donusturuculer;

/// <summary>
/// <see cref="Para"/> değer nesnesini veritabanında tek bir <c>numeric(10,2)</c> sütunu olarak saklar.
/// Okurken yeniden <see cref="Para"/> oluşturulduğu için veritabanından gelen tutar da aynı kurallarla doğrulanır.
/// </summary>
public sealed class ParaDonusturucu() : ValueConverter<Para, decimal>(
    para => para.Tutar,
    tutar => new Para(tutar));
