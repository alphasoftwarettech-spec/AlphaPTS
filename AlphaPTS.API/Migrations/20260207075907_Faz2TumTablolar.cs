using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaPTS.API.Migrations
{
    /// <inheritdoc />
    public partial class Faz2TumTablolar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TabloKontor_TabloAbone_AboneID",
                table: "TabloKontor");

            migrationBuilder.DropColumn(
                name: "BaslangicTarihi",
                table: "TabloKontor");

            migrationBuilder.DropColumn(
                name: "BitisTarihi",
                table: "TabloKontor");

            migrationBuilder.DropColumn(
                name: "KalanKontor",
                table: "TabloKontor");

            migrationBuilder.DropColumn(
                name: "KullanilanKontor",
                table: "TabloKontor");

            migrationBuilder.DropColumn(
                name: "ToplamKontor",
                table: "TabloKontor");

            migrationBuilder.DropColumn(
                name: "Baslangictarihi",
                table: "TabloAbone");

            migrationBuilder.DropColumn(
                name: "Bitistarihi",
                table: "TabloAbone");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "TabloAbone");

            migrationBuilder.DropColumn(
                name: "Grupadi",
                table: "TabloAbone");

            migrationBuilder.DropColumn(
                name: "Kayiteden",
                table: "TabloAbone");

            migrationBuilder.DropColumn(
                name: "OwnerName",
                table: "TabloAbone");

            migrationBuilder.DropColumn(
                name: "OwnerSurname",
                table: "TabloAbone");

            migrationBuilder.DropColumn(
                name: "PhoneNumber",
                table: "TabloAbone");

            migrationBuilder.RenameColumn(
                name: "QuotaResetDate",
                table: "TabloKontor",
                newName: "KotaSifirlamaTarihi");

            migrationBuilder.RenameColumn(
                name: "PlateNumber",
                table: "TabloKontor",
                newName: "Plaka");

            migrationBuilder.RenameColumn(
                name: "MonthlyEntries",
                table: "TabloKontor",
                newName: "AylikGiris");

            migrationBuilder.RenameColumn(
                name: "IsUnlimited",
                table: "TabloKontor",
                newName: "Sinirsiz");

            migrationBuilder.RenameColumn(
                name: "CurrentEntries",
                table: "TabloKontor",
                newName: "MevcutGiris");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "TabloAbone",
                newName: "GuncellemeTarihi");

            migrationBuilder.RenameColumn(
                name: "Gender",
                table: "TabloAbone",
                newName: "Cinsiyet");

            migrationBuilder.AlterColumn<int>(
                name: "AboneID",
                table: "TabloKontor",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<DateTime>(
                name: "KotaSifirlamaTarihi",
                table: "TabloKontor",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<string>(
                name: "Plaka",
                table: "TabloKontor",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<DateTime>(
                name: "Tarihsaat",
                table: "TabloKontor",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AlterColumn<string>(
                name: "Soyadi",
                table: "TabloAbone",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Renk",
                table: "TabloAbone",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Plaka",
                table: "TabloAbone",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "Model",
                table: "TabloAbone",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Marka",
                table: "TabloAbone",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Gsm",
                table: "TabloAbone",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Daire",
                table: "TabloAbone",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Blok",
                table: "TabloAbone",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Bilgi",
                table: "TabloAbone",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Adi",
                table: "TabloAbone",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "GuncellemeTarihi",
                table: "TabloAbone",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Cinsiyet",
                table: "TabloAbone",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateTable(
                name: "TabloBinalar",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BinaKodu = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BinaAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Adres = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ToplamKat = table.Column<int>(type: "int", nullable: true),
                    ToplamDaire = table.Column<int>(type: "int", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OlusturanID = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloBinalar", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloBloklar",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BlokAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloBloklar", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloBlokTanimlari",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BlokAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloBlokTanimlari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloDaireKontorlari",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DaireID = table.Column<int>(type: "int", nullable: true),
                    KotaTipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MaksimumGiris = table.Column<int>(type: "int", nullable: true),
                    MevcutGiris = table.Column<int>(type: "int", nullable: true),
                    SifirlamaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OlusturanID = table.Column<int>(type: "int", nullable: true),
                    CikisTarihKontrolAktif = table.Column<bool>(type: "bit", nullable: true),
                    CikisSaatKontrolAktif = table.Column<bool>(type: "bit", nullable: true),
                    KotaAsimiAracBasiUcret = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    OrtakTarifeKullan = table.Column<bool>(type: "bit", nullable: true),
                    OrtakDaireID = table.Column<int>(type: "int", nullable: true),
                    CikisErisimSureAsimiAlarm = table.Column<bool>(type: "bit", nullable: true),
                    SeritGecisSureAsimiAlarm = table.Column<bool>(type: "bit", nullable: true),
                    KapasiteDegistirilebilir = table.Column<bool>(type: "bit", nullable: true),
                    Notlar = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloDaireKontorlari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloDaireler",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BinaID = table.Column<int>(type: "int", nullable: true),
                    DaireNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Kat = table.Column<int>(type: "int", nullable: true),
                    DaireTipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SahibiAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SahibiTelefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SahibiEmail = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SakinSayisi = table.Column<int>(type: "int", nullable: true),
                    MaksimumArac = table.Column<int>(type: "int", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OlusturanID = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloDaireler", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloErisimGruplari",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GrupAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BaslangicSaati = table.Column<TimeSpan>(type: "time", nullable: true),
                    BitisSaati = table.Column<TimeSpan>(type: "time", nullable: true),
                    HaftaSonuIzin = table.Column<bool>(type: "bit", nullable: true),
                    PazartesiIzin = table.Column<bool>(type: "bit", nullable: true),
                    SaliIzin = table.Column<bool>(type: "bit", nullable: true),
                    CarsambaIzin = table.Column<bool>(type: "bit", nullable: true),
                    PersembeIzin = table.Column<bool>(type: "bit", nullable: true),
                    CumaIzin = table.Column<bool>(type: "bit", nullable: true),
                    CumartesiIzin = table.Column<bool>(type: "bit", nullable: true),
                    PazarIzin = table.Column<bool>(type: "bit", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OlusturanID = table.Column<int>(type: "int", nullable: true),
                    ZamanDilimiBaslangic = table.Column<TimeSpan>(type: "time", nullable: true),
                    ZamanDilimiBitis = table.Column<TimeSpan>(type: "time", nullable: true),
                    MaksimumAracSayisi = table.Column<int>(type: "int", nullable: true),
                    BlokID = table.Column<int>(type: "int", nullable: true),
                    BirimNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloErisimGruplari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloGecisGrubuKameralari",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GrupID = table.Column<int>(type: "int", nullable: false),
                    KameraID = table.Column<int>(type: "int", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloGecisGrubuKameralari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloGecisGruplari",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Adi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MaksimumAracSayisi = table.Column<int>(type: "int", nullable: true),
                    PaylasimliGrupID = table.Column<int>(type: "int", nullable: true),
                    KapasiteyeDahil = table.Column<bool>(type: "bit", nullable: false),
                    TarihselMi = table.Column<bool>(type: "bit", nullable: false),
                    TarihselTip = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TarihselBaslangic = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TarihselBitis = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CikisTarihselEngel = table.Column<bool>(type: "bit", nullable: false),
                    CikisGunSaatKontrol = table.Column<bool>(type: "bit", nullable: false),
                    Bilgi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CikisTarihEngeli = table.Column<bool>(type: "bit", nullable: false),
                    CikisSaatKontrolu = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloGecisGruplari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloKapasiteGruplari",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GrupAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ToplamKapasite = table.Column<int>(type: "int", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    KapasiteAktifMi = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloKapasiteGruplari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloKullaniciMailAyarlari",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TetikleyiciAnahtar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    AliciEmail = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    ResimliMi = table.Column<bool>(type: "bit", nullable: false),
                    AralikGun = table.Column<int>(type: "int", nullable: false),
                    BitisSaati = table.Column<TimeSpan>(type: "time", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloKullaniciMailAyarlari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloKullaniciRolleri",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciID = table.Column<int>(type: "int", nullable: true),
                    RolID = table.Column<int>(type: "int", nullable: true),
                    AtanmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AtayanKullaniciID = table.Column<int>(type: "int", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloKullaniciRolleri", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloMailSunucuYapilandirma",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MailTipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SmtpSunucu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    SmtpPort = table.Column<int>(type: "int", nullable: false),
                    GondericiEmail = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    GondericiSifre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SslTlsKullan = table.Column<bool>(type: "bit", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloMailSunucuYapilandirma", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloMailTetikleyiciTanimlari",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TetikleyiciAnahtar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    GorunenAd = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Kategori = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    SiraNo = table.Column<int>(type: "int", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloMailTetikleyiciTanimlari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloMailTetikleyiciTipleri",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kod = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Adi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloMailTetikleyiciTipleri", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloMisafirAraclar",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MisafirAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SakinAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    GecisGrubuID = table.Column<int>(type: "int", nullable: false),
                    GirisTarihSaat = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TahminiCikisTarihSaat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Durum = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Notlar = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OlusturanID = table.Column<int>(type: "int", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    GirisSaati = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CikisSaati = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BariyerAcildi = table.Column<bool>(type: "bit", nullable: true),
                    KameraID = table.Column<int>(type: "int", nullable: true),
                    CikisKullanici = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CikisKameraID = table.Column<int>(type: "int", nullable: true),
                    CikisKameraAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    GecisNoktalari = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SonIslem = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PlakaResimYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AracResimYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AracModeli = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AracRengi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AracMarkasi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MisafirSoyadi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TcNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Blok = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Daire = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SakinSoyadi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    GecisTipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ZiyaretSuresi = table.Column<int>(type: "int", nullable: true),
                    SureBirimi = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CikistaDurdur = table.Column<bool>(type: "bit", nullable: true),
                    MisafirIptalEdildi = table.Column<bool>(type: "bit", nullable: true),
                    SureAsimindaCikisEngelle = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloMisafirAraclar", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloplakaGecisGruplari",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlakaID = table.Column<int>(type: "int", nullable: false),
                    GrupID = table.Column<int>(type: "int", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    AtanmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BlokID = table.Column<int>(type: "int", nullable: true),
                    DaireID = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloplakaGecisGruplari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloRoller",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RolAdi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloRoller", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloRolYetkileri",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RolID = table.Column<int>(type: "int", nullable: true),
                    YetkiID = table.Column<int>(type: "int", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloRolYetkileri", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloSenaryoTipleri",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SenaryoAdi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Oncelik = table.Column<int>(type: "int", nullable: true),
                    Renk = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    TekrarPencereDakika = table.Column<int>(type: "int", nullable: false),
                    CikisaIzinVer = table.Column<bool>(type: "bit", nullable: false),
                    KotaGerekli = table.Column<bool>(type: "bit", nullable: true),
                    ErisimGrubuGerekli = table.Column<bool>(type: "bit", nullable: true),
                    DaireGerekli = table.Column<bool>(type: "bit", nullable: true),
                    OtomatikBariyerAc = table.Column<bool>(type: "bit", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Adi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloSenaryoTipleri", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloSistemAyarlari",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AyarAnahtari = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AyarDegeri = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Kategori = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuncelleyenID = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloSistemAyarlari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloYetkiler",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    YetkiAnahtari = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Kategori = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloYetkiler", x => x.ID);
                });

            migrationBuilder.AddForeignKey(
                name: "FK_TabloKontor_TabloAbone_AboneID",
                table: "TabloKontor",
                column: "AboneID",
                principalTable: "TabloAbone",
                principalColumn: "ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TabloKontor_TabloAbone_AboneID",
                table: "TabloKontor");

            migrationBuilder.DropTable(
                name: "TabloBinalar");

            migrationBuilder.DropTable(
                name: "TabloBloklar");

            migrationBuilder.DropTable(
                name: "TabloBlokTanimlari");

            migrationBuilder.DropTable(
                name: "TabloDaireKontorlari");

            migrationBuilder.DropTable(
                name: "TabloDaireler");

            migrationBuilder.DropTable(
                name: "TabloErisimGruplari");

            migrationBuilder.DropTable(
                name: "TabloGecisGrubuKameralari");

            migrationBuilder.DropTable(
                name: "TabloGecisGruplari");

            migrationBuilder.DropTable(
                name: "TabloKapasiteGruplari");

            migrationBuilder.DropTable(
                name: "TabloKullaniciMailAyarlari");

            migrationBuilder.DropTable(
                name: "TabloKullaniciRolleri");

            migrationBuilder.DropTable(
                name: "TabloMailSunucuYapilandirma");

            migrationBuilder.DropTable(
                name: "TabloMailTetikleyiciTanimlari");

            migrationBuilder.DropTable(
                name: "TabloMailTetikleyiciTipleri");

            migrationBuilder.DropTable(
                name: "TabloMisafirAraclar");

            migrationBuilder.DropTable(
                name: "TabloplakaGecisGruplari");

            migrationBuilder.DropTable(
                name: "TabloRoller");

            migrationBuilder.DropTable(
                name: "TabloRolYetkileri");

            migrationBuilder.DropTable(
                name: "TabloSenaryoTipleri");

            migrationBuilder.DropTable(
                name: "TabloSistemAyarlari");

            migrationBuilder.DropTable(
                name: "TabloYetkiler");

            migrationBuilder.DropColumn(
                name: "Tarihsaat",
                table: "TabloKontor");

            migrationBuilder.RenameColumn(
                name: "Sinirsiz",
                table: "TabloKontor",
                newName: "IsUnlimited");

            migrationBuilder.RenameColumn(
                name: "Plaka",
                table: "TabloKontor",
                newName: "PlateNumber");

            migrationBuilder.RenameColumn(
                name: "MevcutGiris",
                table: "TabloKontor",
                newName: "CurrentEntries");

            migrationBuilder.RenameColumn(
                name: "KotaSifirlamaTarihi",
                table: "TabloKontor",
                newName: "QuotaResetDate");

            migrationBuilder.RenameColumn(
                name: "AylikGiris",
                table: "TabloKontor",
                newName: "MonthlyEntries");

            migrationBuilder.RenameColumn(
                name: "GuncellemeTarihi",
                table: "TabloAbone",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "Cinsiyet",
                table: "TabloAbone",
                newName: "Gender");

            migrationBuilder.AlterColumn<int>(
                name: "AboneID",
                table: "TabloKontor",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PlateNumber",
                table: "TabloKontor",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "QuotaResetDate",
                table: "TabloKontor",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BaslangicTarihi",
                table: "TabloKontor",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BitisTarihi",
                table: "TabloKontor",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KalanKontor",
                table: "TabloKontor",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "KullanilanKontor",
                table: "TabloKontor",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ToplamKontor",
                table: "TabloKontor",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "Soyadi",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Renk",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Plaka",
                table: "TabloAbone",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Model",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Marka",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Gsm",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Daire",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Blok",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Bilgi",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Adi",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "TabloAbone",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<string>(
                name: "Gender",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "Baslangictarihi",
                table: "TabloAbone",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "Bitistarihi",
                table: "TabloAbone",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Grupadi",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Kayiteden",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OwnerName",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OwnerSurname",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumber",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddForeignKey(
                name: "FK_TabloKontor_TabloAbone_AboneID",
                table: "TabloKontor",
                column: "AboneID",
                principalTable: "TabloAbone",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
