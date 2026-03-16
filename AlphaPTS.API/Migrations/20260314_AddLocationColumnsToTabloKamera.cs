using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaPTS.API.Migrations
{
    /// <inheritdoc />
    public partial class AddLocationColumnsToTabloKamera : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add Lokasyonid column to TabloKamera
            migrationBuilder.AddColumn<int>(
                name: "Lokasyonid",
                table: "TabloKamera",
                type: "int",
                nullable: true);

            // Add LocationCode column to TabloKamera
            migrationBuilder.AddColumn<string>(
                name: "LocationCode",
                table: "TabloKamera",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            // Create index on LocationCode for faster filtering
            migrationBuilder.CreateIndex(
                name: "IX_TabloKamera_LocationCode",
                table: "TabloKamera",
                column: "LocationCode");

            // Create index on Lokasyonid for foreign key lookups
            migrationBuilder.CreateIndex(
                name: "IX_TabloKamera_Lokasyonid",
                table: "TabloKamera",
                column: "Lokasyonid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop indexes
            migrationBuilder.DropIndex(
                name: "IX_TabloKamera_LocationCode",
                table: "TabloKamera");

            migrationBuilder.DropIndex(
                name: "IX_TabloKamera_Lokasyonid",
                table: "TabloKamera");

            // Remove columns
            migrationBuilder.DropColumn(
                name: "LocationCode",
                table: "TabloKamera");

            migrationBuilder.DropColumn(
                name: "Lokasyonid",
                table: "TabloKamera");
        }
    }
}
