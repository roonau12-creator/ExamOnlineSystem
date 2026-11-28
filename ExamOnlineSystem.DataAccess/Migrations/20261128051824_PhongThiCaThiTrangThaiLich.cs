using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ExamOnlineSystem.Migrations
{
    /// <inheritdoc />
    public partial class PhongThiCaThiTrangThaiLich : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PhongThiId",
                table: "SinhVienDuThis",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SoBaoDanh",
                table: "SinhVienDuThis",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ThemThuCong",
                table: "SinhVienDuThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "CaThiId",
                table: "LichThis",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LyDoHuy",
                table: "LichThis",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TinhTrang",
                table: "LichThis",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PhongThiId",
                table: "GiamThiLichThis",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CaThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenCa = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    GioBatDau = table.Column<TimeOnly>(type: "time", nullable: false),
                    GioKetThuc = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaThis", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PhongThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaPhong = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenPhong = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DiaDiem = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SucChua = table.Column<int>(type: "int", nullable: false),
                    DangSuDung = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhongThis", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SinhVienBiLoais",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LichThiId = table.Column<int>(type: "int", nullable: false),
                    SinhVienId = table.Column<int>(type: "int", nullable: false),
                    LyDo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NgayLoai = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SinhVienBiLoais", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SinhVienBiLoais_LichThis_LichThiId",
                        column: x => x.LichThiId,
                        principalTable: "LichThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SinhVienBiLoais_SinhViens_SinhVienId",
                        column: x => x.SinhVienId,
                        principalTable: "SinhViens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PhongLichThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LichThiId = table.Column<int>(type: "int", nullable: false),
                    PhongThiId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhongLichThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhongLichThis_LichThis_LichThiId",
                        column: x => x.LichThiId,
                        principalTable: "LichThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PhongLichThis_PhongThis_PhongThiId",
                        column: x => x.PhongThiId,
                        principalTable: "PhongThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "CaThis",
                columns: new[] { "Id", "GioBatDau", "GioKetThuc", "TenCa" },
                values: new object[,]
                {
                    { 1, new TimeOnly(7, 0, 0), new TimeOnly(9, 0, 0), "Ca 1" },
                    { 2, new TimeOnly(9, 15, 0), new TimeOnly(11, 15, 0), "Ca 2" },
                    { 3, new TimeOnly(13, 0, 0), new TimeOnly(15, 0, 0), "Ca 3" },
                    { 4, new TimeOnly(15, 15, 0), new TimeOnly(17, 15, 0), "Ca 4" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_SinhVienDuThis_PhongThiId",
                table: "SinhVienDuThis",
                column: "PhongThiId");

            migrationBuilder.CreateIndex(
                name: "IX_LichThis_CaThiId",
                table: "LichThis",
                column: "CaThiId");

            migrationBuilder.CreateIndex(
                name: "IX_GiamThiLichThis_PhongThiId",
                table: "GiamThiLichThis",
                column: "PhongThiId");

            migrationBuilder.CreateIndex(
                name: "IX_CaThis_TenCa",
                table: "CaThis",
                column: "TenCa",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhongLichThis_LichThiId_PhongThiId",
                table: "PhongLichThis",
                columns: new[] { "LichThiId", "PhongThiId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhongLichThis_PhongThiId",
                table: "PhongLichThis",
                column: "PhongThiId");

            migrationBuilder.CreateIndex(
                name: "IX_PhongThis_MaPhong",
                table: "PhongThis",
                column: "MaPhong",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SinhVienBiLoais_LichThiId_SinhVienId",
                table: "SinhVienBiLoais",
                columns: new[] { "LichThiId", "SinhVienId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SinhVienBiLoais_SinhVienId",
                table: "SinhVienBiLoais",
                column: "SinhVienId");

            migrationBuilder.AddForeignKey(
                name: "FK_GiamThiLichThis_PhongThis_PhongThiId",
                table: "GiamThiLichThis",
                column: "PhongThiId",
                principalTable: "PhongThis",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LichThis_CaThis_CaThiId",
                table: "LichThis",
                column: "CaThiId",
                principalTable: "CaThis",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_SinhVienDuThis_PhongThis_PhongThiId",
                table: "SinhVienDuThis",
                column: "PhongThiId",
                principalTable: "PhongThis",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GiamThiLichThis_PhongThis_PhongThiId",
                table: "GiamThiLichThis");

            migrationBuilder.DropForeignKey(
                name: "FK_LichThis_CaThis_CaThiId",
                table: "LichThis");

            migrationBuilder.DropForeignKey(
                name: "FK_SinhVienDuThis_PhongThis_PhongThiId",
                table: "SinhVienDuThis");

            migrationBuilder.DropTable(
                name: "CaThis");

            migrationBuilder.DropTable(
                name: "PhongLichThis");

            migrationBuilder.DropTable(
                name: "SinhVienBiLoais");

            migrationBuilder.DropTable(
                name: "PhongThis");

            migrationBuilder.DropIndex(
                name: "IX_SinhVienDuThis_PhongThiId",
                table: "SinhVienDuThis");

            migrationBuilder.DropIndex(
                name: "IX_LichThis_CaThiId",
                table: "LichThis");

            migrationBuilder.DropIndex(
                name: "IX_GiamThiLichThis_PhongThiId",
                table: "GiamThiLichThis");

            migrationBuilder.DropColumn(
                name: "PhongThiId",
                table: "SinhVienDuThis");

            migrationBuilder.DropColumn(
                name: "SoBaoDanh",
                table: "SinhVienDuThis");

            migrationBuilder.DropColumn(
                name: "ThemThuCong",
                table: "SinhVienDuThis");

            migrationBuilder.DropColumn(
                name: "CaThiId",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "LyDoHuy",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "TinhTrang",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "PhongThiId",
                table: "GiamThiLichThis");
        }
    }
}
