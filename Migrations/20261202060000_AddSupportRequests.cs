using HotelManagement.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManagement.Migrations;

[DbContext(typeof(HotelDbContext))]
[Migration("20261202060000_AddSupportRequests")]
public partial class AddSupportRequests : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "YeuCauHoTro",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                AccountId = table.Column<int>(type: "int", nullable: false),
                BookingId = table.Column<int>(type: "int", nullable: false),
                BookingCode = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                CustomerName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                CustomerPhone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                CurrentCheckIn = table.Column<DateTime>(type: "datetime2", nullable: false),
                CurrentCheckOut = table.Column<DateTime>(type: "datetime2", nullable: false),
                RequestedCheckIn = table.Column<DateTime>(type: "datetime2", nullable: true),
                RequestedCheckOut = table.Column<DateTime>(type: "datetime2", nullable: true),
                Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                StaffReply = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                HandledBy = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_YeuCauHoTro", x => x.Id);
                table.ForeignKey(
                    name: "FK_YeuCauHoTro_DatPhong_BookingId",
                    column: x => x.BookingId,
                    principalTable: "DatPhong",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_YeuCauHoTro_TaiKhoan_AccountId",
                    column: x => x.AccountId,
                    principalTable: "TaiKhoan",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_YeuCauHoTro_AccountId",
            table: "YeuCauHoTro",
            column: "AccountId");

        migrationBuilder.CreateIndex(
            name: "IX_YeuCauHoTro_BookingId",
            table: "YeuCauHoTro",
            column: "BookingId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "YeuCauHoTro");
    }
}
