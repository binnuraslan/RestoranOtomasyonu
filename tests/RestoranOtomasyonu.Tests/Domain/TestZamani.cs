namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Testlerin saate bağlı olmaması için kullanılan sabit zaman (UTC).</summary>
internal static class TestZamani
{
    public static readonly DateTime Simdi = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);
}
