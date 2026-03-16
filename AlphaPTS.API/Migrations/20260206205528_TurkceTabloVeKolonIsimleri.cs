using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaPTS.API.Migrations
{
    /// <inheritdoc />
    public partial class TurkceTabloVeKolonIsimleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Quotas_Subscribers_SubscriberId",
                table: "Quotas");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Users",
                table: "Users");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Subscribers",
                table: "Subscribers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Quotas",
                table: "Quotas");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Cameras",
                table: "Cameras");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AccessLogs",
                table: "AccessLogs");

            migrationBuilder.RenameTable(
                name: "Users",
                newName: "TabloKullanici");

            migrationBuilder.RenameTable(
                name: "Subscribers",
                newName: "TabloAbone");

            migrationBuilder.RenameTable(
                name: "Quotas",
                newName: "TabloKontor");

            migrationBuilder.RenameTable(
                name: "Cameras",
                newName: "TabloKamera");

            migrationBuilder.RenameTable(
                name: "AccessLogs",
                newName: "TabloGecis");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "TabloKullanici",
                newName: "ID");

            migrationBuilder.RenameColumn(
                name: "Username",
                table: "TabloKullanici",
                newName: "KullaniciAdi");

            migrationBuilder.RenameColumn(
                name: "Role",
                table: "TabloKullanici",
                newName: "Rol");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "TabloKullanici",
                newName: "Aktif");

            migrationBuilder.RenameColumn(
                name: "FullName",
                table: "TabloKullanici",
                newName: "AdSoyad");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "TabloKullanici",
                newName: "OlusturmaTarihi");

            migrationBuilder.RenameIndex(
                name: "IX_Users_Username",
                table: "TabloKullanici",
                newName: "IX_TabloKullanici_KullaniciAdi");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "TabloAbone",
                newName: "ID");

            migrationBuilder.RenameColumn(
                name: "VehicleModel",
                table: "TabloAbone",
                newName: "Model");

            migrationBuilder.RenameColumn(
                name: "VehicleColor",
                table: "TabloAbone",
                newName: "Renk");

            migrationBuilder.RenameColumn(
                name: "VehicleBrand",
                table: "TabloAbone",
                newName: "Marka");

            migrationBuilder.RenameColumn(
                name: "PlateNumber",
                table: "TabloAbone",
                newName: "Plaka");

            migrationBuilder.RenameColumn(
                name: "Notes",
                table: "TabloAbone",
                newName: "Bilgi");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "TabloAbone",
                newName: "Aktif");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "TabloAbone",
                newName: "Kayiteden");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "TabloAbone",
                newName: "Tarihsaat");

            migrationBuilder.RenameColumn(
                name: "Block",
                table: "TabloAbone",
                newName: "Blok");

            migrationBuilder.RenameColumn(
                name: "Apartment",
                table: "TabloAbone",
                newName: "Daire");

            migrationBuilder.RenameIndex(
                name: "IX_Subscribers_PlateNumber",
                table: "TabloAbone",
                newName: "IX_TabloAbone_Plaka");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "TabloKontor",
                newName: "ID");

            migrationBuilder.RenameColumn(
                name: "SubscriberId",
                table: "TabloKontor",
                newName: "AboneID");

            migrationBuilder.RenameIndex(
                name: "IX_Quotas_SubscriberId",
                table: "TabloKontor",
                newName: "IX_TabloKontor_AboneID");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "TabloKamera",
                newName: "ID");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "TabloKamera",
                newName: "Adi");

            migrationBuilder.RenameColumn(
                name: "Location",
                table: "TabloKamera",
                newName: "Lokasyon");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "TabloKamera",
                newName: "Aktif");

            migrationBuilder.RenameColumn(
                name: "IpAddress",
                table: "TabloKamera",
                newName: "IpAdresi");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "TabloGecis",
                newName: "ID");

            migrationBuilder.RenameColumn(
                name: "PlateNumber",
                table: "TabloGecis",
                newName: "Plaka");

            migrationBuilder.RenameColumn(
                name: "EventTime",
                table: "TabloGecis",
                newName: "Tarihsaat");

            migrationBuilder.RenameIndex(
                name: "IX_AccessLogs_PlateNumber",
                table: "TabloGecis",
                newName: "IX_TabloGecis_Plaka");

            migrationBuilder.RenameIndex(
                name: "IX_AccessLogs_EventTime",
                table: "TabloGecis",
                newName: "IX_TabloGecis_Tarihsaat");

            migrationBuilder.AddColumn<string>(
                name: "Sifre",
                table: "TabloKullanici",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "SonGiris",
                table: "TabloKullanici",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Adi",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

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
                name: "Gsm",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Soyadi",
                table: "TabloAbone",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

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

            migrationBuilder.AddColumn<string>(
                name: "Brand",
                table: "TabloKamera",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HotKey",
                table: "TabloKamera",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "KullaniciAdi",
                table: "TabloKamera",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Sifre",
                table: "TabloKamera",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "StreamUrl",
                table: "TabloKamera",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Yon",
                table: "TabloKamera",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Aciklama",
                table: "TabloGecis",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Kameraid",
                table: "TabloGecis",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Yon",
                table: "TabloGecis",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "islemok",
                table: "TabloGecis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddPrimaryKey(
                name: "PK_TabloKullanici",
                table: "TabloKullanici",
                column: "ID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TabloAbone",
                table: "TabloAbone",
                column: "ID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TabloKontor",
                table: "TabloKontor",
                column: "ID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TabloKamera",
                table: "TabloKamera",
                column: "ID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TabloGecis",
                table: "TabloGecis",
                column: "ID");

            migrationBuilder.CreateTable(
                name: "TabloAyar",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SettingKey = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SettingValue = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Anahtar = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Deger = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Kategori = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloAyar", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloIndirim",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IndirimKodu = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IndirimTipi = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IndirimDegeri = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    MinimumAmount = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    MaximumDiscount = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    GecerlilikBaslangic = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GecerlilikBitis = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsageLimit = table.Column<int>(type: "int", nullable: true),
                    UsageCount = table.Column<int>(type: "int", nullable: false),
                    MaksimumKullanimSayisi = table.Column<int>(type: "int", nullable: true),
                    MevcutKullanimSayisi = table.Column<int>(type: "int", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloIndirim", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloKioskTerminal",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TerminalKodu = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Lokasyon = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IpAdresi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PosTerminalID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    YaziciModeli = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Cevrimici = table.Column<bool>(type: "bit", nullable: false),
                    SonSinyal = table.Column<DateTime>(type: "datetime2", nullable: true),
                    KurulumTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloKioskTerminal", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloOnOdemeKart",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KartNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    KartTipi = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BaslangicDegeri = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    KalanDeger = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    AktivasyonTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SonKullanmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SahibiAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SahibiTelefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloOnOdemeKart", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloTarife",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tarifeadi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TarifeTipi = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TemelFiyat = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    SaatlikUcret = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    GunlukUcret = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    HaftalikUcret = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    AylikUcret = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    UcretsizDakika = table.Column<int>(type: "int", nullable: false),
                    TolereansDakika = table.Column<int>(type: "int", nullable: false),
                    MaxDailyFee = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    MaksimumGunlukUcret = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    Aktif = table.Column<bool>(type: "bit", nullable: false),
                    GecerlilikBaslangic = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GecerlilikBitis = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloTarife", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "TabloOtoparkOturumu",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Plaka = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GirisTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CikisTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SureDakika = table.Column<int>(type: "int", nullable: false),
                    EntryImagePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ExitImagePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    GirisKameraID = table.Column<int>(type: "int", nullable: true),
                    CikisKameraID = table.Column<int>(type: "int", nullable: true),
                    TarifeID = table.Column<int>(type: "int", nullable: false),
                    HesaplananUcret = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    PaidAmount = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    ToplamUcret = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    OdemeDurumu = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PaymentTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReceiptNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IndirimTutari = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    IndirimID = table.Column<int>(type: "int", nullable: true),
                    DiscountReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notlar = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloOtoparkOturumu", x => x.ID);
                    table.ForeignKey(
                        name: "FK_TabloOtoparkOturumu_TabloTarife_TarifeID",
                        column: x => x.TarifeID,
                        principalTable: "TabloTarife",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TabloKasa",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OturumID = table.Column<int>(type: "int", nullable: false),
                    Tutar = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    OdemeTipi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OdemeDurumu = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IslemNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    POSTerminalId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CardLastFourDigits = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    FisNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PaymentTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IslemYapan = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IadeTutari = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    RefundTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IadeNedeni = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notlar = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OdemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IadeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabloKasa", x => x.ID);
                    table.ForeignKey(
                        name: "FK_TabloKasa_TabloOtoparkOturumu_OturumID",
                        column: x => x.OturumID,
                        principalTable: "TabloOtoparkOturumu",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TabloIndirim_IndirimKodu",
                table: "TabloIndirim",
                column: "IndirimKodu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TabloKasa_OdemeDurumu",
                table: "TabloKasa",
                column: "OdemeDurumu");

            migrationBuilder.CreateIndex(
                name: "IX_TabloKasa_OturumID",
                table: "TabloKasa",
                column: "OturumID");

            migrationBuilder.CreateIndex(
                name: "IX_TabloKioskTerminal_TerminalKodu",
                table: "TabloKioskTerminal",
                column: "TerminalKodu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TabloOnOdemeKart_KartNo",
                table: "TabloOnOdemeKart",
                column: "KartNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TabloOtoparkOturumu_GirisTarihi",
                table: "TabloOtoparkOturumu",
                column: "GirisTarihi");

            migrationBuilder.CreateIndex(
                name: "IX_TabloOtoparkOturumu_OdemeDurumu",
                table: "TabloOtoparkOturumu",
                column: "OdemeDurumu");

            migrationBuilder.CreateIndex(
                name: "IX_TabloOtoparkOturumu_Plaka",
                table: "TabloOtoparkOturumu",
                column: "Plaka");

            migrationBuilder.CreateIndex(
                name: "IX_TabloOtoparkOturumu_TarifeID",
                table: "TabloOtoparkOturumu",
                column: "TarifeID");

            migrationBuilder.CreateIndex(
                name: "IX_TabloTarife_Aktif",
                table: "TabloTarife",
                column: "Aktif");

            migrationBuilder.AddForeignKey(
                name: "FK_TabloKontor_TabloAbone_AboneID",
                table: "TabloKontor",
                column: "AboneID",
                principalTable: "TabloAbone",
                principalColumn: "ID",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TabloKontor_TabloAbone_AboneID",
                table: "TabloKontor");

            migrationBuilder.DropTable(
                name: "TabloAyar");

            migrationBuilder.DropTable(
                name: "TabloIndirim");

            migrationBuilder.DropTable(
                name: "TabloKasa");

            migrationBuilder.DropTable(
                name: "TabloKioskTerminal");

            migrationBuilder.DropTable(
                name: "TabloOnOdemeKart");

            migrationBuilder.DropTable(
                name: "TabloOtoparkOturumu");

            migrationBuilder.DropTable(
                name: "TabloTarife");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TabloKullanici",
                table: "TabloKullanici");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TabloKontor",
                table: "TabloKontor");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TabloKamera",
                table: "TabloKamera");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TabloGecis",
                table: "TabloGecis");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TabloAbone",
                table: "TabloAbone");

            migrationBuilder.DropColumn(
                name: "Sifre",
                table: "TabloKullanici");

            migrationBuilder.DropColumn(
                name: "SonGiris",
                table: "TabloKullanici");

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
                name: "Brand",
                table: "TabloKamera");

            migrationBuilder.DropColumn(
                name: "HotKey",
                table: "TabloKamera");

            migrationBuilder.DropColumn(
                name: "KullaniciAdi",
                table: "TabloKamera");

            migrationBuilder.DropColumn(
                name: "Sifre",
                table: "TabloKamera");

            migrationBuilder.DropColumn(
                name: "StreamUrl",
                table: "TabloKamera");

            migrationBuilder.DropColumn(
                name: "Yon",
                table: "TabloKamera");

            migrationBuilder.DropColumn(
                name: "Aciklama",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "Kameraid",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "Yon",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "islemok",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "Adi",
                table: "TabloAbone");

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
                name: "Gsm",
                table: "TabloAbone");

            migrationBuilder.DropColumn(
                name: "Soyadi",
                table: "TabloAbone");

            migrationBuilder.RenameTable(
                name: "TabloKullanici",
                newName: "Users");

            migrationBuilder.RenameTable(
                name: "TabloKontor",
                newName: "Quotas");

            migrationBuilder.RenameTable(
                name: "TabloKamera",
                newName: "Cameras");

            migrationBuilder.RenameTable(
                name: "TabloGecis",
                newName: "AccessLogs");

            migrationBuilder.RenameTable(
                name: "TabloAbone",
                newName: "Subscribers");

            migrationBuilder.RenameColumn(
                name: "ID",
                table: "Users",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "Rol",
                table: "Users",
                newName: "Role");

            migrationBuilder.RenameColumn(
                name: "OlusturmaTarihi",
                table: "Users",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "KullaniciAdi",
                table: "Users",
                newName: "Username");

            migrationBuilder.RenameColumn(
                name: "Aktif",
                table: "Users",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "AdSoyad",
                table: "Users",
                newName: "FullName");

            migrationBuilder.RenameIndex(
                name: "IX_TabloKullanici_KullaniciAdi",
                table: "Users",
                newName: "IX_Users_Username");

            migrationBuilder.RenameColumn(
                name: "ID",
                table: "Quotas",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "AboneID",
                table: "Quotas",
                newName: "SubscriberId");

            migrationBuilder.RenameIndex(
                name: "IX_TabloKontor_AboneID",
                table: "Quotas",
                newName: "IX_Quotas_SubscriberId");

            migrationBuilder.RenameColumn(
                name: "ID",
                table: "Cameras",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "Lokasyon",
                table: "Cameras",
                newName: "Location");

            migrationBuilder.RenameColumn(
                name: "IpAdresi",
                table: "Cameras",
                newName: "IpAddress");

            migrationBuilder.RenameColumn(
                name: "Aktif",
                table: "Cameras",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "Adi",
                table: "Cameras",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "ID",
                table: "AccessLogs",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "Tarihsaat",
                table: "AccessLogs",
                newName: "EventTime");

            migrationBuilder.RenameColumn(
                name: "Plaka",
                table: "AccessLogs",
                newName: "PlateNumber");

            migrationBuilder.RenameIndex(
                name: "IX_TabloGecis_Tarihsaat",
                table: "AccessLogs",
                newName: "IX_AccessLogs_EventTime");

            migrationBuilder.RenameIndex(
                name: "IX_TabloGecis_Plaka",
                table: "AccessLogs",
                newName: "IX_AccessLogs_PlateNumber");

            migrationBuilder.RenameColumn(
                name: "ID",
                table: "Subscribers",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "Tarihsaat",
                table: "Subscribers",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "Renk",
                table: "Subscribers",
                newName: "VehicleColor");

            migrationBuilder.RenameColumn(
                name: "Plaka",
                table: "Subscribers",
                newName: "PlateNumber");

            migrationBuilder.RenameColumn(
                name: "Model",
                table: "Subscribers",
                newName: "VehicleModel");

            migrationBuilder.RenameColumn(
                name: "Marka",
                table: "Subscribers",
                newName: "VehicleBrand");

            migrationBuilder.RenameColumn(
                name: "Kayiteden",
                table: "Subscribers",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "Daire",
                table: "Subscribers",
                newName: "Apartment");

            migrationBuilder.RenameColumn(
                name: "Blok",
                table: "Subscribers",
                newName: "Block");

            migrationBuilder.RenameColumn(
                name: "Bilgi",
                table: "Subscribers",
                newName: "Notes");

            migrationBuilder.RenameColumn(
                name: "Aktif",
                table: "Subscribers",
                newName: "IsActive");

            migrationBuilder.RenameIndex(
                name: "IX_TabloAbone_Plaka",
                table: "Subscribers",
                newName: "IX_Subscribers_PlateNumber");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Users",
                table: "Users",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Quotas",
                table: "Quotas",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Cameras",
                table: "Cameras",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AccessLogs",
                table: "AccessLogs",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Subscribers",
                table: "Subscribers",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Quotas_Subscribers_SubscriberId",
                table: "Quotas",
                column: "SubscriberId",
                principalTable: "Subscribers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
