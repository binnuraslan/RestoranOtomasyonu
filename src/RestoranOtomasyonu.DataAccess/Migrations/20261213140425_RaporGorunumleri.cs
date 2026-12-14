using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestoranOtomasyonu.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class RaporGorunumleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Raporların hesapları SQL görünümlerinde (view) bir kez tanımlanır. Günler ve saatler Türkiye saatine
            // göre hesaplanır; tutar hesabı ödeme tetikleyicisindeki (odeme_toplami_kontrol) kuralla aynıdır.

            // Kapanmış ve iptal edilmiş siparişler: bir sipariş bir satır.
            migrationBuilder.Sql("""
                CREATE VIEW vw_siparis_raporu AS
                WITH kalem AS (
                    SELECT siparis_id,
                           COALESCE(SUM(birim_fiyat * adet) FILTER (WHERE durum <> 'IptalEdildi'), 0) AS ara_toplam,
                           COUNT(*) FILTER (WHERE durum = 'IptalEdildi')                             AS iptal_kalem_sayisi,
                           COALESCE(SUM(birim_fiyat * adet) FILTER (WHERE durum = 'IptalEdildi'), 0) AS iptal_kalem_tutari
                    FROM siparis_kalemleri
                    GROUP BY siparis_id
                ), odeme AS (
                    SELECT siparis_id,
                           COALESCE(SUM(tutar) FILTER (WHERE yontem = 'Nakit'), 0) AS nakit,
                           COALESCE(SUM(tutar) FILTER (WHERE yontem = 'Kart'), 0)  AS kart
                    FROM odemeler
                    GROUP BY siparis_id
                )
                SELECT s.id                                                                        AS siparis_id,
                       (s.acilis_zamani AT TIME ZONE 'Europe/Istanbul')::date                      AS acilis_gunu,
                       EXTRACT(HOUR FROM s.acilis_zamani AT TIME ZONE 'Europe/Istanbul')::int      AS acilis_saati,
                       EXTRACT(ISODOW FROM s.acilis_zamani AT TIME ZONE 'Europe/Istanbul')::int    AS acilis_hafta_gunu,
                       (s.kapanis_zamani AT TIME ZONE 'Europe/Istanbul')::date                     AS kapanis_gunu,
                       s.garson_id,
                       p.ad || ' ' || p.soyad                                                      AS garson_adi,
                       s.durum = 'IptalEdildi'                                                     AS iptal_mi,
                       s.kisi_sayisi,
                       COALESCE(k.ara_toplam, 0)::numeric(12,2)                                    AS ara_toplam,
                       i.indirim::numeric(12,2)                                                    AS indirim_tutari,
                       (COALESCE(k.ara_toplam, 0) - i.indirim)::numeric(12,2)                      AS toplam,
                       COALESCE(o.nakit, 0)::numeric(12,2)                                         AS nakit,
                       COALESCE(o.kart, 0)::numeric(12,2)                                          AS kart,
                       COALESCE(k.iptal_kalem_sayisi, 0)::int                                      AS iptal_kalem_sayisi,
                       COALESCE(k.iptal_kalem_tutari, 0)::numeric(12,2)                            AS iptal_kalem_tutari
                FROM siparisler s
                JOIN personeller p ON p.id = s.garson_id
                LEFT JOIN kalem k ON k.siparis_id = s.id
                LEFT JOIN odeme o ON o.siparis_id = s.id
                CROSS JOIN LATERAL (
                    SELECT CASE s.indirim_turu
                               WHEN 'Yuzde' THEN round(COALESCE(k.ara_toplam, 0) * s.indirim_degeri / 100, 2)
                               WHEN 'Tutar' THEN LEAST(s.indirim_degeri, COALESCE(k.ara_toplam, 0))
                               ELSE 0
                           END AS indirim
                ) i
                WHERE s.durum IN ('Kapandi', 'IptalEdildi');
                """);

            // Kapanan siparişlerde ürünlerin günlük satışı (iptal edilen kalemler hariç, indirim öncesi tutar).
            migrationBuilder.Sql("""
                CREATE VIEW vw_urun_satislari AS
                SELECT (s.kapanis_zamani AT TIME ZONE 'Europe/Istanbul')::date AS gun,
                       k.urun_id,
                       u.ad                                                   AS urun_adi,
                       u.kategori_id,
                       c.ad                                                   AS kategori_adi,
                       SUM(k.adet)::int                                       AS adet,
                       SUM(k.birim_fiyat * k.adet)::numeric(12,2)             AS tutar
                FROM siparis_kalemleri k
                JOIN siparisler s  ON s.id = k.siparis_id
                JOIN urunler u     ON u.id = k.urun_id
                JOIN kategoriler c ON c.id = u.kategori_id
                WHERE s.durum = 'Kapandi' AND k.durum <> 'IptalEdildi'
                GROUP BY 1, k.urun_id, u.ad, u.kategori_id, c.ad;
                """);

            // Malzemelerin günlük, türe göre toplanmış stok hareketleri.
            migrationBuilder.Sql("""
                CREATE VIEW vw_stok_hareketleri_gunluk AS
                SELECT (zaman AT TIME ZONE 'Europe/Istanbul')::date AS gun,
                       malzeme_id,
                       tur,
                       SUM(miktar)                                  AS miktar
                FROM stok_hareketleri
                GROUP BY 1, malzeme_id, tur;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS vw_stok_hareketleri_gunluk;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS vw_urun_satislari;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS vw_siparis_raporu;");
        }
    }
}
