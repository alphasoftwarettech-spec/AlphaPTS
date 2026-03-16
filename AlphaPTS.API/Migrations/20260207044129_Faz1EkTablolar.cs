using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaPTS.API.Migrations
{
    /// <inheritdoc />
    public partial class Faz1EkTablolar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TabloKaraListe",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Neden = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EklenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Ekleyen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EkleyenKullaniciID = table.Column<int>(type: "int", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    BaslangicTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BitisTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AlarmTipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TespitteUyar = table.Column<bool>(type: "bit", nullable: false),
                    Notlar = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloKaraListe", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloPlakalar",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PlakaRengi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PlakaTipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SahibiAdi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SahibiTelefon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SahibiEmail = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AracMarkasi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AracModeli = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AracYili = table.Column<int>(type: "int", nullable: true),
                    AracTipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AracRengi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AracBoyutu = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AracUzunlugu = table.Column<float>(type: "real", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Olusturan = table.Column<int>(type: "int", nullable: true),
                    Notlar = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SakinAdi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BlokID = table.Column<int>(type: "int", nullable: true),
                    DaireNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Cinsiyet = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    KaraListede = table.Column<bool>(type: "bit", nullable: false),
                    AsiriGecisAlarmi = table.Column<bool>(type: "bit", nullable: false),
                    ErisimEngelliMi = table.Column<bool>(type: "bit", nullable: false),
                    TarihBazliErisim = table.Column<bool>(type: "bit", nullable: false),
                    ErisimBaslangicTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ErisimBitisTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AracDurumu = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloPlakalar", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloSistemAktiviteLog",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LogZamani = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LogSeviyesi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Kategori = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Islem = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Mesaj = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Detaylar = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    KullaniciAdi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    KullaniciID = table.Column<int>(type: "int", nullable: true),
                    IpAdresi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    HttpMetodu = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DurumKodu = table.Column<int>(type: "int", nullable: true),
                    Sure = table.Column<long>(type: "bigint", nullable: true),
                    Hata = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HataIzleme = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloSistemAktiviteLog", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloTanimsizAraclar",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IlkGorulenZaman = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SonGorulenZaman = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GorulmeSayisi = table.Column<int>(type: "int", nullable: false),
                    KameraKanali = table.Column<int>(type: "int", nullable: true),
                    PlakaResimYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AracResimYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AracRengi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AracTipi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Onaylandi = table.Column<bool>(type: "bit", nullable: false),
                    Onaylayan = table.Column<int>(type: "int", nullable: true),
                    OnayZamani = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RedNedeni = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notlar = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloTanimsizAraclar", x => x.ID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TabloKaraListe_Aktif",
                table: "TabloKaraListe",
                column: "Aktif");

            migrationBuilder.CreateIndex(
                name: "IX_TabloKaraListe_Plaka",
                table: "TabloKaraListe",
                column: "Plaka");

            migrationBuilder.CreateIndex(
                name: "IX_TabloPlakalar_Plaka",
                table: "TabloPlakalar",
                column: "Plaka",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TabloSistemAktiviteLog_Kategori",
                table: "TabloSistemAktiviteLog",
                column: "Kategori");

            migrationBuilder.CreateIndex(
                name: "IX_TabloSistemAktiviteLog_LogZamani",
                table: "TabloSistemAktiviteLog",
                column: "LogZamani");

            migrationBuilder.CreateIndex(
                name: "IX_TabloTanimsizAraclar_Plaka",
                table: "TabloTanimsizAraclar",
                column: "Plaka");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TabloKaraListe");

            migrationBuilder.DropTable(
                name: "TabloPlakalar");

            migrationBuilder.DropTable(
                name: "TabloSistemAktiviteLog");

            migrationBuilder.DropTable(
                name: "TabloTanimsizAraclar");
        }
    }
}
