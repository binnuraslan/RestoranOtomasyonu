using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestoranOtomasyonu.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SiparisHesapIstendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "hesap_istendi_zamani",
                table: "siparisler",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_siparisler_hesap_istendi",
                table: "siparisler",
                sql: "hesap_istendi_zamani IS NULL OR durum = 'Acik'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_siparisler_hesap_istendi",
                table: "siparisler");

            migrationBuilder.DropColumn(
                name: "hesap_istendi_zamani",
                table: "siparisler");
        }
    }
}
