using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaPTS.API.Migrations
{
    /// <inheritdoc />
    public partial class Faz3UcretliOtoparkVeAltyapi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TabloAboneFiyat",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Aboneid = table.Column<int>(type: "int", nullable: true),
                    Tarifeadi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Fiyat = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Baslangictarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Bitistarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Odemetarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Odemetipiadi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Operator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Aylikgirissayisi = table.Column<int>(type: "int", nullable: true),
                    Mevcutgirissayisi = table.Column<int>(type: "int", nullable: true),
                    Sinirsiz = table.Column<bool>(type: "bit", nullable: true),
                    Kotasifirlamatarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LokasyonID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloAboneFiyat", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloAboneIade",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Aboneid = table.Column<int>(type: "int", nullable: true),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Iadetutari = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Iadetarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Operator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloAboneIade", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloBorcluListesi",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Borctutari = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Borctarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Tarifeadi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Odendi = table.Column<bool>(type: "bit", nullable: true),
                    Odemetarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LokasyonID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloBorcluListesi", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloClient",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LokasyonID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LokasyonAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IpAdresi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MacAdresi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    SonSinyal = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Versiyon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ClientTipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloClient", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloCode",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KodTipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    KodDegeri = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SiraIndex = table.Column<int>(type: "int", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloCode", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloHgsTahsilat",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Tarihsaat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AboneID = table.Column<int>(type: "int", nullable: true),
                    GecisID = table.Column<int>(type: "int", nullable: true),
                    HGSOdemeReferansNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Fiyat = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    LokasyonID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    islemOk = table.Column<bool>(type: "bit", nullable: true),
                    DataLog = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloHgsTahsilat", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloHizKoridorKamera",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KameraAdi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    KameraIP = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    KameraID = table.Column<int>(type: "int", nullable: true),
                    HizLimiti = table.Column<int>(type: "int", nullable: true),
                    Yon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Mesafe = table.Column<int>(type: "int", nullable: true),
                    EslesmeKameraID = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloHizKoridorKamera", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloKartTarifeEslestirme",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KartID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    TarifeAdi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloKartTarifeEslestirme", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloMemorial",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Giristarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Cikistarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Giriskamera = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Cikiskamera = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Tarifeadi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Fiyat = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Odemetipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Operator = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LokasyonID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Abonemi = table.Column<bool>(type: "bit", nullable: true),
                    Sure = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloMemorial", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloMerkeziOdemeCikis",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    islemtarihsaat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Cikistarihsaat = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloMerkeziOdemeCikis", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloOdemeTipi",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Odemetipi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AsimdaUcretCiksin = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloOdemeTipi", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloOnOdemeUcret",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TarifeAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Sure = table.Column<int>(type: "int", nullable: true),
                    Fiyat = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    KisiBasiUcret = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    YazarKasaPlu = table.Column<int>(type: "int", nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloOnOdemeUcret", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloPlakaSureAsim",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CikisTarihsaat = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloPlakaSureAsim", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloPlakaTarifeEslestirme",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TarifeAdi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BolumAdi = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloPlakaTarifeEslestirme", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloSira",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SiraNo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloSira", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloVale",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GirisTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CikisTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CikisYapti = table.Column<bool>(type: "bit", nullable: true),
                    AdiSoyadi = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Telefon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Bilgi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Notu = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloVale", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloVersiyon",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LokasyonID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Versiyon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LokasyonAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AktifKullanici = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BaslangicSaati = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProgramUpTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloVersiyon", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloWebApi",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LokasyonID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TarihSaat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WebApiGonder = table.Column<bool>(type: "bit", nullable: true),
                    WebApiLink = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WebApiData = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WebApislemOkData = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WebApiContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    WebApiGonderildi = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloWebApi", x => x.ID);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TabloAboneFiyat");

            migrationBuilder.DropTable(
                name: "TabloAboneIade");

            migrationBuilder.DropTable(
                name: "TabloBorcluListesi");

            migrationBuilder.DropTable(
                name: "TabloClient");

            migrationBuilder.DropTable(
                name: "TabloCode");

            migrationBuilder.DropTable(
                name: "TabloHgsTahsilat");

            migrationBuilder.DropTable(
                name: "TabloHizKoridorKamera");

            migrationBuilder.DropTable(
                name: "TabloKartTarifeEslestirme");

            migrationBuilder.DropTable(
                name: "TabloMemorial");

            migrationBuilder.DropTable(
                name: "TabloMerkeziOdemeCikis");

            migrationBuilder.DropTable(
                name: "TabloOdemeTipi");

            migrationBuilder.DropTable(
                name: "TabloOnOdemeUcret");

            migrationBuilder.DropTable(
                name: "TabloPlakaSureAsim");

            migrationBuilder.DropTable(
                name: "TabloPlakaTarifeEslestirme");

            migrationBuilder.DropTable(
                name: "TabloSira");

            migrationBuilder.DropTable(
                name: "TabloVale");

            migrationBuilder.DropTable(
                name: "TabloVersiyon");

            migrationBuilder.DropTable(
                name: "TabloWebApi");
        }
    }
}
