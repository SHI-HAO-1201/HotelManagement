using HotelManagement.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManagement.Migrations;

[DbContext(typeof(HotelDbContext))]
[Migration("20261202050000_AddCustomerAccountLink")]
public partial class AddCustomerAccountLink : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CustomerId",
            table: "TaiKhoan",
            type: "int",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_TaiKhoan_CustomerId",
            table: "TaiKhoan",
            column: "CustomerId",
            unique: true,
            filter: "[CustomerId] IS NOT NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_TaiKhoan_KhachHang_CustomerId",
            table: "TaiKhoan",
            column: "CustomerId",
            principalTable: "KhachHang",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_TaiKhoan_KhachHang_CustomerId",
            table: "TaiKhoan");

        migrationBuilder.DropIndex(
            name: "IX_TaiKhoan_CustomerId",
            table: "TaiKhoan");

        migrationBuilder.DropColumn(
            name: "CustomerId",
            table: "TaiKhoan");
    }
}
