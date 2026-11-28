using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExamOnlineSystem.Migrations
{
    /// <inheritdoc />
    public partial class QuyTrinhPhucKhao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DeXuatChapNhan",
                table: "PhucKhaos",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeXuatJson",
                table: "PhucKhaos",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GhiChuTraLai",
                table: "PhucKhaos",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NgayDeXuat",
                table: "PhucKhaos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NgayTiepNhan",
                table: "PhucKhaos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NguoiTiepNhanId",
                table: "PhucKhaos",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhanHoiDeXuat",
                table: "PhucKhaos",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TenNguoiTiepNhan",
                table: "PhucKhaos",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PhucKhaoBuocs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PhucKhaoId = table.Column<int>(type: "int", nullable: false),
                    Buoc = table.Column<int>(type: "int", nullable: false),
                    TenNguoiThucHien = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ThoiDiem = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhucKhaoBuocs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhucKhaoBuocs_PhucKhaos_PhucKhaoId",
                        column: x => x.PhucKhaoId,
                        principalTable: "PhucKhaos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PhucKhaoBuocs_PhucKhaoId",
                table: "PhucKhaoBuocs",
                column: "PhucKhaoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PhucKhaoBuocs");

            migrationBuilder.DropColumn(
                name: "DeXuatChapNhan",
                table: "PhucKhaos");

            migrationBuilder.DropColumn(
                name: "DeXuatJson",
                table: "PhucKhaos");

            migrationBuilder.DropColumn(
                name: "GhiChuTraLai",
                table: "PhucKhaos");

            migrationBuilder.DropColumn(
                name: "NgayDeXuat",
                table: "PhucKhaos");

            migrationBuilder.DropColumn(
                name: "NgayTiepNhan",
                table: "PhucKhaos");

            migrationBuilder.DropColumn(
                name: "NguoiTiepNhanId",
                table: "PhucKhaos");

            migrationBuilder.DropColumn(
                name: "PhanHoiDeXuat",
                table: "PhucKhaos");

            migrationBuilder.DropColumn(
                name: "TenNguoiTiepNhan",
                table: "PhucKhaos");
        }
    }
}
