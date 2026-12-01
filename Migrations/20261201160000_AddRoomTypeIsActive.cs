using HotelManagement.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HotelManagement.Migrations;

[DbContext(typeof(HotelDbContext))]
[Migration("20261201160000_AddRoomTypeIsActive")]
public sealed class AddRoomTypeIsActive : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "LoaiPhong",
            type: "bit",
            nullable: false,
            defaultValue: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "IsActive", table: "LoaiPhong");
    }
}
