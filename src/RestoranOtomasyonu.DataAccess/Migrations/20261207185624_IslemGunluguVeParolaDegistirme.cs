using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RestoranOtomasyonu.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class IslemGunluguVeParolaDegistirme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "parola_degistirilmeli",
                table: "personeller",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "islem_kayitlari",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    personel_id = table.Column<int>(type: "integer", nullable: true),
                    kullanici_adi = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    zaman = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_islem_kayitlari", x => x.id);
                    table.CheckConstraint("ck_islem_kayitlari_tur", "tur IN ('GirisYapildi', 'BasariliOlmayanGiris', 'GirisKilitlendi', 'CikisYapildi', 'OturumZamanAsimi', 'ParolaDegistirildi', 'ParolaSifirlandi', 'PersonelEklendi', 'PersonelGuncellendi', 'PersonelPasiflestirildi', 'PersonelAktiflestirildi', 'PersonelSilindi', 'KalemIptalEdildi', 'SiparisIptalEdildi', 'IndirimUygulandi', 'IndirimKaldirildi', 'OdemesizKapatildi', 'MasaDevredildi', 'FiyatDegistirildi', 'FireKaydedildi', 'SayimYapildi')");
                    table.ForeignKey(
                        name: "fk_islem_kayitlari_personeller_personel_id",
                        column: x => x.personel_id,
                        principalTable: "personeller",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_islem_kayitlari_personel_id_zaman",
                table: "islem_kayitlari",
                columns: new[] { "personel_id", "zaman" });

            migrationBuilder.CreateIndex(
                name: "ix_islem_kayitlari_zaman",
                table: "islem_kayitlari",
                column: "zaman",
                descending: new bool[0]);

            // İşlem günlüğü yalnızca eklenebilir: kayıtlar uygulama dışından (ör. pgAdmin) bile
            // değiştirilemez ya da silinemez. Böylece günlük, yapılan işlemlerin güvenilir kanıtı olur.
            migrationBuilder.Sql("""
                CREATE FUNCTION islem_kaydi_degistirilemez() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'İşlem günlüğü kayıtları değiştirilemez ve silinemez.'
                        USING ERRCODE = 'restrict_violation', CONSTRAINT = 'tg_islem_kayitlari_degistirilemez';
                END;
                $$;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER tg_islem_kayitlari_degistirilemez
                    BEFORE UPDATE OR DELETE ON islem_kayitlari
                    FOR EACH ROW EXECUTE FUNCTION islem_kaydi_degistirilemez();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tg_islem_kayitlari_degistirilemez ON islem_kayitlari;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS islem_kaydi_degistirilemez();");

            migrationBuilder.DropTable(
                name: "islem_kayitlari");

            migrationBuilder.DropColumn(
                name: "parola_degistirilmeli",
                table: "personeller");
        }
    }
}
