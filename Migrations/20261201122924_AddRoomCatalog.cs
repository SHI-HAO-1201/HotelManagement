using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LoaiPhong",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Badge = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    VietnameseTitle = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    FloorRange = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    DefaultAreaSqm = table.Column<int>(type: "int", nullable: false),
                    MaxGuests = table.Column<int>(type: "int", nullable: false),
                    CapacityText = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    BedConfig = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    ViewDescription = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    BasePricePerNight = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PriceRangeText = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    HighlightsText = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TotalRooms = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoaiPhong", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Phong",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoomNumber = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Floor = table.Column<int>(type: "int", nullable: false),
                    RoomTypeId = table.Column<int>(type: "int", nullable: false),
                    IsFamilyRoom = table.Column<bool>(type: "bit", nullable: false),
                    AreaSqm = table.Column<int>(type: "int", nullable: false),
                    CapacityText = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    MaxGuests = table.Column<int>(type: "int", nullable: false),
                    BedroomCount = table.Column<int>(type: "int", nullable: false),
                    BedCount = table.Column<int>(type: "int", nullable: false),
                    BathroomCount = table.Column<int>(type: "int", nullable: false),
                    HasKitchen = table.Column<bool>(type: "bit", nullable: false),
                    HasTV = table.Column<bool>(type: "bit", nullable: false),
                    HasWashingMachine = table.Column<bool>(type: "bit", nullable: false),
                    HasRangeHood = table.Column<bool>(type: "bit", nullable: false),
                    BedConfig = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    ViewDescription = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    VisualTheme = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IconClass = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Phong", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Phong_LoaiPhong_RoomTypeId",
                        column: x => x.RoomTypeId,
                        principalTable: "LoaiPhong",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GiaPhong",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    PricePerNight = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PriceRangeText = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EffectiveTo = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaPhong", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GiaPhong_Phong_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Phong",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VatDungPhong",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NeedsMaintenance = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VatDungPhong", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VatDungPhong_Phong_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Phong",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GiaPhong_RoomId_EffectiveFrom",
                table: "GiaPhong",
                columns: new[] { "RoomId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoaiPhong_Code",
                table: "LoaiPhong",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Phong_RoomNumber",
                table: "Phong",
                column: "RoomNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Phong_RoomTypeId",
                table: "Phong",
                column: "RoomTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_VatDungPhong_RoomId",
                table: "VatDungPhong",
                column: "RoomId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GiaPhong");

            migrationBuilder.DropTable(
                name: "VatDungPhong");

            migrationBuilder.DropTable(
                name: "Phong");

            migrationBuilder.DropTable(
                name: "LoaiPhong");
        }
    }
}
