using HotelManagement.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManagement.Migrations;

[DbContext(typeof(HotelDbContext))]
[Migration("20261201170000_AddSeasonalIncreasePercent")]
public partial class AddSeasonalIncreasePercent : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_GiaPhong_RoomId_EffectiveFrom",
            table: "GiaPhong");

        migrationBuilder.CreateIndex(
            name: "IX_GiaPhong_RoomId_EffectiveFrom",
            table: "GiaPhong",
            columns: new[] { "RoomId", "EffectiveFrom" });

        migrationBuilder.AddColumn<decimal>(
            name: "IncreasePercent",
            table: "GiaPhong",
            type: "decimal(5,2)",
            precision: 5,
            scale: 2,
            nullable: false,
            defaultValue: 0m);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "IncreasePercent", table: "GiaPhong");
        migrationBuilder.DropIndex(name: "IX_GiaPhong_RoomId_EffectiveFrom", table: "GiaPhong");
        migrationBuilder.CreateIndex(
            name: "IX_GiaPhong_RoomId_EffectiveFrom",
            table: "GiaPhong",
            columns: new[] { "RoomId", "EffectiveFrom" },
            unique: true);
    }
}
