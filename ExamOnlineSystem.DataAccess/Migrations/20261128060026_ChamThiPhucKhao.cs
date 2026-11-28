using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExamOnlineSystem.Migrations
{
    /// <inheritdoc />
    public partial class ChamThiPhucKhao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NgayXacNhanKetQua",
                table: "LichThis",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NguoiXacNhan",
                table: "LichThis",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TinhDiemTungPhan",
                table: "LichThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "TinhDiemTungPhan",
                table: "KyThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "GiamKhaoLichThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LichThiId = table.Column<int>(type: "int", nullable: false),
                    ApplicationUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    NgayPhanCong = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiamKhaoLichThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GiamKhaoLichThis_AspNetUsers_ApplicationUserId",
                        column: x => x.ApplicationUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GiamKhaoLichThis_LichThis_LichThiId",
                        column: x => x.LichThiId,
                        principalTable: "LichThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LichSuDiems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanThiId = table.Column<int>(type: "int", nullable: false),
                    CauHoiLanThiId = table.Column<int>(type: "int", nullable: false),
                    DiemCu = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    DiemMoi = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    LyDo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PhucKhao = table.Column<bool>(type: "bit", nullable: false),
                    NguoiChamId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TenNguoiCham = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ThoiDiem = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuDiems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LichSuDiems_CauHoiLanThis_CauHoiLanThiId",
                        column: x => x.CauHoiLanThiId,
                        principalTable: "CauHoiLanThis",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LichSuDiems_LanThis_LanThiId",
                        column: x => x.LanThiId,
                        principalTable: "LanThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PhucKhaos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanThiId = table.Column<int>(type: "int", nullable: false),
                    LyDo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    NgayGui = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    PhanHoi = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DiemTruoc = table.Column<double>(type: "float", nullable: true),
                    DiemSau = table.Column<double>(type: "float", nullable: true),
                    TenNguoiXuLy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NgayXuLy = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhucKhaos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhucKhaos_LanThis_LanThiId",
                        column: x => x.LanThiId,
                        principalTable: "LanThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GiamKhaoLichThis_ApplicationUserId",
                table: "GiamKhaoLichThis",
                column: "ApplicationUserId");

            migrationBuilder.CreateIndex(
                name: "IX_GiamKhaoLichThis_LichThiId_ApplicationUserId",
                table: "GiamKhaoLichThis",
                columns: new[] { "LichThiId", "ApplicationUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LichSuDiems_CauHoiLanThiId",
                table: "LichSuDiems",
                column: "CauHoiLanThiId");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuDiems_LanThiId",
                table: "LichSuDiems",
                column: "LanThiId");

            migrationBuilder.CreateIndex(
                name: "IX_PhucKhaos_LanThiId",
                table: "PhucKhaos",
                column: "LanThiId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GiamKhaoLichThis");

            migrationBuilder.DropTable(
                name: "LichSuDiems");

            migrationBuilder.DropTable(
                name: "PhucKhaos");

            migrationBuilder.DropColumn(
                name: "NgayXacNhanKetQua",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "NguoiXacNhan",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "TinhDiemTungPhan",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "TinhDiemTungPhan",
                table: "KyThis");
        }
    }
}
