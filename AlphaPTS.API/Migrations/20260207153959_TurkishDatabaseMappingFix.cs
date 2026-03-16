using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaPTS.API.Migrations
{
    /// <inheritdoc />
    public partial class TurkishDatabaseMappingFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastLoginAt",
                table: "TabloKullanici");

            migrationBuilder.DropColumn(
                name: "Password",
                table: "TabloKullanici");

            migrationBuilder.DropColumn(
                name: "CameraLocation",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "EventType",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "IsSubscriber",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "OwnerName",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "PlateImagePath",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "VehicleColor",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "VehicleImagePath",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "VehicleType",
                table: "TabloGecis");

            migrationBuilder.AddColumn<int>(
                name: "SubscriberId1",
                table: "TabloKontor",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AboneID",
                table: "TabloGecis",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TabloKontor_SubscriberId1",
                table: "TabloKontor",
                column: "SubscriberId1");

            migrationBuilder.CreateIndex(
                name: "IX_TabloGecis_AboneID",
                table: "TabloGecis",
                column: "AboneID");

            migrationBuilder.CreateIndex(
                name: "IX_TabloGecis_Kameraid",
                table: "TabloGecis",
                column: "Kameraid");

            migrationBuilder.AddForeignKey(
                name: "FK_TabloGecis_TabloAbone_AboneID",
                table: "TabloGecis",
                column: "AboneID",
                principalTable: "TabloAbone",
                principalColumn: "ID",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_TabloGecis_TabloKamera_Kameraid",
                table: "TabloGecis",
                column: "Kameraid",
                principalTable: "TabloKamera",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TabloKontor_TabloAbone_SubscriberId1",
                table: "TabloKontor",
                column: "SubscriberId1",
                principalTable: "TabloAbone",
                principalColumn: "ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TabloGecis_TabloAbone_AboneID",
                table: "TabloGecis");

            migrationBuilder.DropForeignKey(
                name: "FK_TabloGecis_TabloKamera_Kameraid",
                table: "TabloGecis");

            migrationBuilder.DropForeignKey(
                name: "FK_TabloKontor_TabloAbone_SubscriberId1",
                table: "TabloKontor");

            migrationBuilder.DropIndex(
                name: "IX_TabloKontor_SubscriberId1",
                table: "TabloKontor");

            migrationBuilder.DropIndex(
                name: "IX_TabloGecis_AboneID",
                table: "TabloGecis");

            migrationBuilder.DropIndex(
                name: "IX_TabloGecis_Kameraid",
                table: "TabloGecis");

            migrationBuilder.DropColumn(
                name: "SubscriberId1",
                table: "TabloKontor");

            migrationBuilder.DropColumn(
                name: "AboneID",
                table: "TabloGecis");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLoginAt",
                table: "TabloKullanici",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Password",
                table: "TabloKullanici",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CameraLocation",
                table: "TabloGecis",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "EventType",
                table: "TabloGecis",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsSubscriber",
                table: "TabloGecis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "OwnerName",
                table: "TabloGecis",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PlateImagePath",
                table: "TabloGecis",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "VehicleColor",
                table: "TabloGecis",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "VehicleImagePath",
                table: "TabloGecis",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "VehicleType",
                table: "TabloGecis",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
