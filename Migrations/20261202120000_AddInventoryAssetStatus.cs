using HotelManagement.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManagement.Migrations;

[DbContext(typeof(HotelDbContext))]
[Migration("20261202120000_AddInventoryAssetStatus")]
public partial class AddInventoryAssetStatus : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Status",
            table: "VatDungPhong",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "Đã trang bị");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Status", table: "VatDungPhong");
    }
}
