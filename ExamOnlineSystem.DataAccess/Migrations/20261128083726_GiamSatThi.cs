using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExamOnlineSystem.Migrations
{
    /// <inheritdoc />
    public partial class GiamSatThi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "GiamSatWebcam",
                table: "LichThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PhutChupAnh",
                table: "LichThis",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<bool>(
                name: "YeuCauToanManHinh",
                table: "LichThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "IpGanNhat",
                table: "LanThis",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LanCuoiTinHieu",
                table: "LanThis",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LyDoDinhChi",
                table: "LanThis",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MaThietBi",
                table: "LanThis",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MatKetNoi",
                table: "LanThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PhutBuThem",
                table: "LanThis",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TrangThaiCamera",
                table: "LanThis",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "TrinhDuyet",
                table: "LanThis",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "GiamSatWebcam",
                table: "KyThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PhutChupAnh",
                table: "KyThis",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<bool>(
                name: "YeuCauToanManHinh",
                table: "KyThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AnhGiamSats",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanThiId = table.Column<int>(type: "int", nullable: false),
                    ThoiGian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LyDo = table.Column<int>(type: "int", nullable: false),
                    TenFile = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnhGiamSats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnhGiamSats_LanThis_LanThiId",
                        column: x => x.LanThiId,
                        principalTable: "LanThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NhatKyThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanThiId = table.Column<int>(type: "int", nullable: false),
                    ThoiGian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Loai = table.Column<int>(type: "int", nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    NguoiThucHien = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    DaXemLuc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhatKyThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NhatKyThis_LanThis_LanThiId",
                        column: x => x.LanThiId,
                        principalTable: "LanThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnhGiamSats_LanThiId_ThoiGian",
                table: "AnhGiamSats",
                columns: new[] { "LanThiId", "ThoiGian" });

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyThis_LanThiId_Loai_ThoiGian",
                table: "NhatKyThis",
                columns: new[] { "LanThiId", "Loai", "ThoiGian" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnhGiamSats");

            migrationBuilder.DropTable(
                name: "NhatKyThis");

            migrationBuilder.DropColumn(
                name: "GiamSatWebcam",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "PhutChupAnh",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "YeuCauToanManHinh",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "IpGanNhat",
                table: "LanThis");

            migrationBuilder.DropColumn(
                name: "LanCuoiTinHieu",
                table: "LanThis");

            migrationBuilder.DropColumn(
                name: "LyDoDinhChi",
                table: "LanThis");

            migrationBuilder.DropColumn(
                name: "MaThietBi",
                table: "LanThis");

            migrationBuilder.DropColumn(
                name: "MatKetNoi",
                table: "LanThis");

            migrationBuilder.DropColumn(
                name: "PhutBuThem",
                table: "LanThis");

            migrationBuilder.DropColumn(
                name: "TrangThaiCamera",
                table: "LanThis");

            migrationBuilder.DropColumn(
                name: "TrinhDuyet",
                table: "LanThis");

            migrationBuilder.DropColumn(
                name: "GiamSatWebcam",
                table: "KyThis");

            migrationBuilder.DropColumn(
                name: "PhutChupAnh",
                table: "KyThis");

            migrationBuilder.DropColumn(
                name: "YeuCauToanManHinh",
                table: "KyThis");
        }
    }
}
