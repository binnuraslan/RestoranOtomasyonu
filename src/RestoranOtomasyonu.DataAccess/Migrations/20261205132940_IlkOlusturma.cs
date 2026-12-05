using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace RestoranOtomasyonu.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class IlkOlusturma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "alerjenler",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_alerjenler", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "bolgeler",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    sira_no = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    guncelleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    silindi_mi = table.Column<bool>(type: "boolean", nullable: false),
                    silinme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bolgeler", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "kategoriler",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    aciklama = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    sira_no = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    guncelleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    silindi_mi = table.Column<bool>(type: "boolean", nullable: false),
                    silinme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kategoriler", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "musteriler",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    soyad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    telefon = table.Column<string>(type: "character(11)", fixedLength: true, maxLength: 11, nullable: false),
                    eposta = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    notlar = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    guncelleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    silindi_mi = table.Column<bool>(type: "boolean", nullable: false),
                    silinme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_musteriler", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "personeller",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    soyad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    kullanici_adi = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    parola_ozeti = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    telefon = table.Column<string>(type: "character(11)", fixedLength: true, maxLength: 11, nullable: true),
                    ise_giris_tarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    aktif_mi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    rol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    guncelleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    silindi_mi = table.Column<bool>(type: "boolean", nullable: false),
                    silinme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_personeller", x => x.id);
                    table.CheckConstraint("ck_personeller_rol", "rol IN ('Garson', 'Asci', 'Kasiyer', 'Yonetici')");
                });

            migrationBuilder.CreateTable(
                name: "tedarikciler",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    yetkili_kisi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    telefon = table.Column<string>(type: "character(11)", fixedLength: true, maxLength: 11, nullable: true),
                    eposta = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    guncelleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    silindi_mi = table.Column<bool>(type: "boolean", nullable: false),
                    silinme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tedarikciler", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "masalar",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    no = table.Column<int>(type: "integer", nullable: false),
                    kapasite = table.Column<int>(type: "integer", nullable: false),
                    bolge_id = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    guncelleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    silindi_mi = table.Column<bool>(type: "boolean", nullable: false),
                    silinme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_masalar", x => x.id);
                    table.CheckConstraint("ck_masalar_kapasite", "kapasite BETWEEN 1 AND 30");
                    table.CheckConstraint("ck_masalar_no", "no BETWEEN 1 AND 999");
                    table.ForeignKey(
                        name: "fk_masalar_bolgeler_bolge_id",
                        column: x => x.bolge_id,
                        principalTable: "bolgeler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "urunler",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    kategori_id = table.Column<int>(type: "integer", nullable: false),
                    fiyat = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    hazirlama_suresi_dakika = table.Column<int>(type: "integer", nullable: false),
                    satista_mi = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    guncelleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    silindi_mi = table.Column<bool>(type: "boolean", nullable: false),
                    silinme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_urunler", x => x.id);
                    table.CheckConstraint("ck_urunler_fiyat", "fiyat > 0");
                    table.CheckConstraint("ck_urunler_hazirlama_suresi", "hazirlama_suresi_dakika BETWEEN 1 AND 240");
                    table.ForeignKey(
                        name: "fk_urunler_kategoriler_kategori_id",
                        column: x => x.kategori_id,
                        principalTable: "kategoriler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "malzemeler",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    birim = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    mevcut_miktar = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    kritik_seviye = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    tedarikci_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    guncelleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    silindi_mi = table.Column<bool>(type: "boolean", nullable: false),
                    silinme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_malzemeler", x => x.id);
                    table.CheckConstraint("ck_malzemeler_birim", "birim IN ('Gram', 'Mililitre', 'Adet')");
                    table.CheckConstraint("ck_malzemeler_kritik_seviye", "kritik_seviye >= 0");
                    table.CheckConstraint("ck_malzemeler_mevcut_miktar", "mevcut_miktar >= 0");
                    table.ForeignKey(
                        name: "fk_malzemeler_tedarikciler_tedarikci_id",
                        column: x => x.tedarikci_id,
                        principalTable: "tedarikciler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rezervasyonlar",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    musteri_id = table.Column<int>(type: "integer", nullable: false),
                    masa_id = table.Column<int>(type: "integer", nullable: false),
                    baslangic = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    bitis = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    kisi_sayisi = table.Column<int>(type: "integer", nullable: false),
                    durum = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    not_metni = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    iptal_nedeni = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    guncelleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rezervasyonlar", x => x.id);
                    table.CheckConstraint("ck_rezervasyonlar_durum", "durum IN ('Onaylandi', 'Geldi', 'Gelmedi', 'IptalEdildi')");
                    table.CheckConstraint("ck_rezervasyonlar_iptal_nedeni", "(durum = 'IptalEdildi') = (iptal_nedeni IS NOT NULL)");
                    table.CheckConstraint("ck_rezervasyonlar_kisi_sayisi", "kisi_sayisi > 0");
                    table.CheckConstraint("ck_rezervasyonlar_zaman", "bitis > baslangic");
                    table.ForeignKey(
                        name: "fk_rezervasyonlar_masalar_masa_id",
                        column: x => x.masa_id,
                        principalTable: "masalar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rezervasyonlar_musteriler_musteri_id",
                        column: x => x.musteri_id,
                        principalTable: "musteriler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "siparisler",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    masa_id = table.Column<int>(type: "integer", nullable: false),
                    garson_id = table.Column<int>(type: "integer", nullable: false),
                    kisi_sayisi = table.Column<int>(type: "integer", nullable: false),
                    durum = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    acilis_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    kapanis_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    not_metni = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    iptal_nedeni = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    indirim_turu = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    indirim_degeri = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    indirim_nedeni = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    indirim_uygulayan_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    olusturma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    guncelleme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_siparisler", x => x.id);
                    table.CheckConstraint("ck_siparisler_durum", "durum IN ('Acik', 'Kapandi', 'IptalEdildi')");
                    table.CheckConstraint("ck_siparisler_indirim", "(indirim_turu IS NULL AND indirim_degeri IS NULL AND indirim_nedeni IS NULL AND indirim_uygulayan_id IS NULL) OR (indirim_turu = 'Yuzde' AND indirim_degeri > 0 AND indirim_degeri <= 100 AND indirim_nedeni IS NOT NULL) OR (indirim_turu = 'Tutar' AND indirim_degeri > 0 AND indirim_nedeni IS NOT NULL)");
                    table.CheckConstraint("ck_siparisler_indirim_turu", "indirim_turu IN ('Yuzde', 'Tutar')");
                    table.CheckConstraint("ck_siparisler_iptal_nedeni", "(durum = 'IptalEdildi') = (iptal_nedeni IS NOT NULL)");
                    table.CheckConstraint("ck_siparisler_kapanis", "(durum = 'Acik') = (kapanis_zamani IS NULL)");
                    table.CheckConstraint("ck_siparisler_kisi_sayisi", "kisi_sayisi BETWEEN 1 AND 50");
                    table.ForeignKey(
                        name: "fk_siparisler_masalar_masa_id",
                        column: x => x.masa_id,
                        principalTable: "masalar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_siparisler_personeller_garson_id",
                        column: x => x.garson_id,
                        principalTable: "personeller",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_siparisler_personeller_indirim_uygulayan_id",
                        column: x => x.indirim_uygulayan_id,
                        principalTable: "personeller",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "urun_alerjenleri",
                columns: table => new
                {
                    urun_id = table.Column<int>(type: "integer", nullable: false),
                    alerjen_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_urun_alerjenleri", x => new { x.urun_id, x.alerjen_id });
                    table.ForeignKey(
                        name: "fk_urun_alerjenleri_alerjenler_alerjen_id",
                        column: x => x.alerjen_id,
                        principalTable: "alerjenler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_urun_alerjenleri_urunler_urun_id",
                        column: x => x.urun_id,
                        principalTable: "urunler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "urun_fiyat_gecmisi",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    urun_id = table.Column<int>(type: "integer", nullable: false),
                    eski_fiyat = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    yeni_fiyat = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    degisim_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_urun_fiyat_gecmisi", x => x.id);
                    table.CheckConstraint("ck_urun_fiyat_gecmisi_degisim", "eski_fiyat <> yeni_fiyat");
                    table.CheckConstraint("ck_urun_fiyat_gecmisi_yeni_fiyat", "yeni_fiyat > 0");
                    table.ForeignKey(
                        name: "fk_urun_fiyat_gecmisi_urunler_urun_id",
                        column: x => x.urun_id,
                        principalTable: "urunler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "receteler",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    urun_id = table.Column<int>(type: "integer", nullable: false),
                    malzeme_id = table.Column<int>(type: "integer", nullable: false),
                    miktar = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_receteler", x => x.id);
                    table.CheckConstraint("ck_receteler_miktar", "miktar > 0");
                    table.ForeignKey(
                        name: "fk_receteler_malzemeler_malzeme_id",
                        column: x => x.malzeme_id,
                        principalTable: "malzemeler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_receteler_urunler_urun_id",
                        column: x => x.urun_id,
                        principalTable: "urunler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "odemeler",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    siparis_id = table.Column<int>(type: "integer", nullable: false),
                    tutar = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    alan_personel_id = table.Column<int>(type: "integer", nullable: false),
                    zaman = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    yontem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    onay_kodu = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    alinan_tutar = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_odemeler", x => x.id);
                    table.CheckConstraint("ck_odemeler_tutar", "tutar > 0");
                    table.CheckConstraint("ck_odemeler_yontem", "yontem IN ('Nakit', 'Kart')");
                    table.CheckConstraint("ck_odemeler_yontem_alanlari", "(yontem = 'Nakit' AND alinan_tutar IS NOT NULL AND alinan_tutar >= tutar AND onay_kodu IS NULL) OR (yontem = 'Kart' AND alinan_tutar IS NULL)");
                    table.ForeignKey(
                        name: "fk_odemeler_personeller_alan_personel_id",
                        column: x => x.alan_personel_id,
                        principalTable: "personeller",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_odemeler_siparisler_siparis_id",
                        column: x => x.siparis_id,
                        principalTable: "siparisler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "siparis_kalemleri",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    siparis_id = table.Column<int>(type: "integer", nullable: false),
                    urun_id = table.Column<int>(type: "integer", nullable: false),
                    birim_fiyat = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    adet = table.Column<int>(type: "integer", nullable: false),
                    not_metni = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    durum = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    eklenme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    gonderilme_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    hazirlanma_baslangici = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    hazir_olma_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    servis_zamani = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    iptal_nedeni = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_siparis_kalemleri", x => x.id);
                    table.CheckConstraint("ck_siparis_kalemleri_adet", "adet BETWEEN 1 AND 99");
                    table.CheckConstraint("ck_siparis_kalemleri_birim_fiyat", "birim_fiyat >= 0");
                    table.CheckConstraint("ck_siparis_kalemleri_durum", "durum IN ('Beklemede', 'MutfakSirasinda', 'Hazirlaniyor', 'Hazir', 'ServisEdildi', 'IptalEdildi')");
                    table.CheckConstraint("ck_siparis_kalemleri_gonderilme", "(durum = 'Beklemede') = (gonderilme_zamani IS NULL) OR durum = 'IptalEdildi'");
                    table.CheckConstraint("ck_siparis_kalemleri_iptal_nedeni", "(durum = 'IptalEdildi') = (iptal_nedeni IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_siparis_kalemleri_siparisler_siparis_id",
                        column: x => x.siparis_id,
                        principalTable: "siparisler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_siparis_kalemleri_urunler_urun_id",
                        column: x => x.urun_id,
                        principalTable: "urunler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stok_hareketleri",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    malzeme_id = table.Column<int>(type: "integer", nullable: false),
                    tur = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    miktar = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    sonraki_miktar = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    zaman = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    aciklama = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    siparis_kalemi_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stok_hareketleri", x => x.id);
                    table.CheckConstraint("ck_stok_hareketleri_isaret", "(tur = 'Giris' AND miktar > 0) OR (tur IN ('SiparisTuketimi', 'Fire') AND miktar < 0) OR (tur = 'SayimFarki' AND miktar <> 0)");
                    table.CheckConstraint("ck_stok_hareketleri_sonraki_miktar", "sonraki_miktar >= 0");
                    table.CheckConstraint("ck_stok_hareketleri_tur", "tur IN ('Giris', 'SiparisTuketimi', 'Fire', 'SayimFarki')");
                    table.ForeignKey(
                        name: "fk_stok_hareketleri_malzemeler_malzeme_id",
                        column: x => x.malzeme_id,
                        principalTable: "malzemeler",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stok_hareketleri_siparis_kalemleri_siparis_kalemi_id",
                        column: x => x.siparis_kalemi_id,
                        principalTable: "siparis_kalemleri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_alerjenler_ad",
                table: "alerjenler",
                column: "ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bolgeler_ad",
                table: "bolgeler",
                column: "ad",
                unique: true,
                filter: "silindi_mi = false");

            migrationBuilder.CreateIndex(
                name: "ux_kategoriler_ad",
                table: "kategoriler",
                column: "ad",
                unique: true,
                filter: "silindi_mi = false");

            migrationBuilder.CreateIndex(
                name: "ix_malzemeler_tedarikci_id",
                table: "malzemeler",
                column: "tedarikci_id");

            migrationBuilder.CreateIndex(
                name: "ux_malzemeler_ad",
                table: "malzemeler",
                column: "ad",
                unique: true,
                filter: "silindi_mi = false");

            migrationBuilder.CreateIndex(
                name: "ix_masalar_bolge_id",
                table: "masalar",
                column: "bolge_id");

            migrationBuilder.CreateIndex(
                name: "ux_masalar_no",
                table: "masalar",
                column: "no",
                unique: true,
                filter: "silindi_mi = false");

            migrationBuilder.CreateIndex(
                name: "ux_musteriler_telefon",
                table: "musteriler",
                column: "telefon",
                unique: true,
                filter: "silindi_mi = false");

            migrationBuilder.CreateIndex(
                name: "ix_odemeler_alan_personel_id",
                table: "odemeler",
                column: "alan_personel_id");

            migrationBuilder.CreateIndex(
                name: "ix_odemeler_siparis_id",
                table: "odemeler",
                column: "siparis_id");

            migrationBuilder.CreateIndex(
                name: "ix_odemeler_zaman",
                table: "odemeler",
                column: "zaman");

            migrationBuilder.CreateIndex(
                name: "ux_personeller_kullanici_adi",
                table: "personeller",
                column: "kullanici_adi",
                unique: true,
                filter: "silindi_mi = false");

            migrationBuilder.CreateIndex(
                name: "ix_receteler_malzeme_id",
                table: "receteler",
                column: "malzeme_id");

            migrationBuilder.CreateIndex(
                name: "ux_receteler_urun_malzeme",
                table: "receteler",
                columns: new[] { "urun_id", "malzeme_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rezervasyonlar_baslangic",
                table: "rezervasyonlar",
                column: "baslangic");

            migrationBuilder.CreateIndex(
                name: "ix_rezervasyonlar_masa_id",
                table: "rezervasyonlar",
                column: "masa_id");

            migrationBuilder.CreateIndex(
                name: "ix_rezervasyonlar_musteri_id",
                table: "rezervasyonlar",
                column: "musteri_id");

            migrationBuilder.CreateIndex(
                name: "ix_siparis_kalemleri_durum",
                table: "siparis_kalemleri",
                column: "durum");

            migrationBuilder.CreateIndex(
                name: "ix_siparis_kalemleri_siparis_id",
                table: "siparis_kalemleri",
                column: "siparis_id");

            migrationBuilder.CreateIndex(
                name: "ix_siparis_kalemleri_urun_id",
                table: "siparis_kalemleri",
                column: "urun_id");

            migrationBuilder.CreateIndex(
                name: "ix_siparisler_acilis_zamani",
                table: "siparisler",
                column: "acilis_zamani");

            migrationBuilder.CreateIndex(
                name: "ix_siparisler_garson_id",
                table: "siparisler",
                column: "garson_id");

            migrationBuilder.CreateIndex(
                name: "ix_siparisler_indirim_uygulayan_id",
                table: "siparisler",
                column: "indirim_uygulayan_id");

            migrationBuilder.CreateIndex(
                name: "ux_siparisler_masa_acik",
                table: "siparisler",
                column: "masa_id",
                unique: true,
                filter: "durum = 'Acik'");

            migrationBuilder.CreateIndex(
                name: "ix_stok_hareketleri_malzeme_id_zaman",
                table: "stok_hareketleri",
                columns: new[] { "malzeme_id", "zaman" });

            migrationBuilder.CreateIndex(
                name: "ix_stok_hareketleri_siparis_kalemi_id",
                table: "stok_hareketleri",
                column: "siparis_kalemi_id");

            migrationBuilder.CreateIndex(
                name: "ux_tedarikciler_ad",
                table: "tedarikciler",
                column: "ad",
                unique: true,
                filter: "silindi_mi = false");

            migrationBuilder.CreateIndex(
                name: "ix_urun_alerjenleri_alerjen_id",
                table: "urun_alerjenleri",
                column: "alerjen_id");

            migrationBuilder.CreateIndex(
                name: "ix_urun_fiyat_gecmisi_urun_id_degisim_zamani",
                table: "urun_fiyat_gecmisi",
                columns: new[] { "urun_id", "degisim_zamani" });

            migrationBuilder.CreateIndex(
                name: "ix_urunler_kategori_id",
                table: "urunler",
                column: "kategori_id");

            migrationBuilder.CreateIndex(
                name: "ux_urunler_ad",
                table: "urunler",
                column: "ad",
                unique: true,
                filter: "silindi_mi = false");
            // --- EF Core model API'siyle tanımlanamayan veritabanı kuralları ---

            // Aynı masada, zaman aralıkları kesişen iki geçerli (onaylı ya da müşterisi gelmiş) rezervasyon olamaz.
            // btree_gist eklentisi, "masa_id =" ile "zaman aralığı &&" karşılaştırmalarını tek indekste birleştirir.
            migrationBuilder.Sql("""
                ALTER TABLE rezervasyonlar
                    ADD CONSTRAINT ex_rezervasyonlar_masa_zaman
                    EXCLUDE USING gist (masa_id WITH =, tstzrange(baslangic, bitis, '[)') WITH &&)
                    WHERE (durum IN ('Onaylandi', 'Geldi'));
                """);

            // Bir siparişe alınan ödemelerin toplamı, siparişin indirimli tutarını aşamaz.
            // Kural birden çok tabloya baktığı için CHECK ile değil tetikleyiciyle (trigger) uygulanır.
            // Tetikleyici ertelenmiştir (DEFERRABLE INITIALLY DEFERRED): işlem (transaction) sonunda,
            // aynı işlemde eklenen sipariş kalemleri de hesaba katılarak çalışır.
            migrationBuilder.Sql("""
                CREATE FUNCTION odeme_toplami_kontrol() RETURNS trigger
                LANGUAGE plpgsql AS $$
                DECLARE
                    v_siparis   siparisler%ROWTYPE;
                    v_ara       numeric(12,2);
                    v_indirim   numeric(12,2);
                    v_toplam    numeric(12,2);
                    v_odenen    numeric(12,2);
                BEGIN
                    SELECT * INTO v_siparis FROM siparisler WHERE id = NEW.siparis_id;

                    SELECT COALESCE(SUM(birim_fiyat * adet), 0) INTO v_ara
                    FROM siparis_kalemleri
                    WHERE siparis_id = NEW.siparis_id AND durum <> 'IptalEdildi';

                    v_indirim := CASE v_siparis.indirim_turu
                        WHEN 'Yuzde' THEN round(v_ara * v_siparis.indirim_degeri / 100, 2)
                        WHEN 'Tutar' THEN LEAST(v_siparis.indirim_degeri, v_ara)
                        ELSE 0
                    END;
                    v_toplam := v_ara - v_indirim;

                    SELECT COALESCE(SUM(tutar), 0) INTO v_odenen
                    FROM odemeler
                    WHERE siparis_id = NEW.siparis_id;

                    IF v_odenen > v_toplam THEN
                        RAISE EXCEPTION 'Sipariş % için ödemelerin toplamı (%) sipariş tutarını (%) aşıyor.',
                            NEW.siparis_id, v_odenen, v_toplam
                            USING ERRCODE = 'check_violation', CONSTRAINT = 'tg_odemeler_siparis_toplami';
                    END IF;

                    RETURN NULL;
                END;
                $$;

                CREATE CONSTRAINT TRIGGER tg_odemeler_siparis_toplami
                    AFTER INSERT OR UPDATE ON odemeler
                    DEFERRABLE INITIALLY DEFERRED
                    FOR EACH ROW EXECUTE FUNCTION odeme_toplami_kontrol();
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tg_odemeler_siparis_toplami ON odemeler;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS odeme_toplami_kontrol();");
            migrationBuilder.Sql("ALTER TABLE rezervasyonlar DROP CONSTRAINT IF EXISTS ex_rezervasyonlar_masa_zaman;");

            migrationBuilder.DropTable(
                name: "odemeler");

            migrationBuilder.DropTable(
                name: "receteler");

            migrationBuilder.DropTable(
                name: "rezervasyonlar");

            migrationBuilder.DropTable(
                name: "stok_hareketleri");

            migrationBuilder.DropTable(
                name: "urun_alerjenleri");

            migrationBuilder.DropTable(
                name: "urun_fiyat_gecmisi");

            migrationBuilder.DropTable(
                name: "musteriler");

            migrationBuilder.DropTable(
                name: "malzemeler");

            migrationBuilder.DropTable(
                name: "siparis_kalemleri");

            migrationBuilder.DropTable(
                name: "alerjenler");

            migrationBuilder.DropTable(
                name: "tedarikciler");

            migrationBuilder.DropTable(
                name: "siparisler");

            migrationBuilder.DropTable(
                name: "urunler");

            migrationBuilder.DropTable(
                name: "masalar");

            migrationBuilder.DropTable(
                name: "personeller");

            migrationBuilder.DropTable(
                name: "kategoriler");

            migrationBuilder.DropTable(
                name: "bolgeler");
        }
    }
}
