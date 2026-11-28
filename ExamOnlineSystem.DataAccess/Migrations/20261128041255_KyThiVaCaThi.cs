using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExamOnlineSystem.Migrations
{
    /// <inheritdoc />
    public partial class KyThiVaCaThi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "KyThiId",
                table: "LichThis",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SoCauRieng",
                table: "LichThis",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ThoiLuongRieng",
                table: "LichThis",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "TongDiemRieng",
                table: "LichThis",
                type: "float",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "KyThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenKyThi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MonHocId = table.Column<int>(type: "int", nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NguoiTaoId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ThoiLuongRieng = table.Column<int>(type: "int", nullable: true),
                    SoCauRieng = table.Column<int>(type: "int", nullable: true),
                    TongDiemRieng = table.Column<double>(type: "float", nullable: true),
                    DiemDat = table.Column<double>(type: "float", nullable: false),
                    SoLanThiToiDa = table.Column<int>(type: "int", nullable: false),
                    TronCauHoi = table.Column<bool>(type: "bit", nullable: false),
                    TronDapAn = table.Column<bool>(type: "bit", nullable: false),
                    KiemTraRoiTab = table.Column<bool>(type: "bit", nullable: false),
                    SoLanCanhBaoRoiTab = table.Column<int>(type: "int", nullable: false),
                    ChanSaoChep = table.Column<bool>(type: "bit", nullable: false),
                    NoiQuy = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KyThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KyThis_AspNetUsers_NguoiTaoId",
                        column: x => x.NguoiTaoId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_KyThis_MonHocs_MonHocId",
                        column: x => x.MonHocId,
                        principalTable: "MonHocs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LichThis_KyThiId",
                table: "LichThis",
                column: "KyThiId");

            migrationBuilder.CreateIndex(
                name: "IX_KyThis_MonHocId",
                table: "KyThis",
                column: "MonHocId");

            migrationBuilder.CreateIndex(
                name: "IX_KyThis_NguoiTaoId",
                table: "KyThis",
                column: "NguoiTaoId");

            migrationBuilder.AddForeignKey(
                name: "FK_LichThis_KyThis_KyThiId",
                table: "LichThis",
                column: "KyThiId",
                principalTable: "KyThis",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LichThis_KyThis_KyThiId",
                table: "LichThis");

            migrationBuilder.DropTable(
                name: "KyThis");

            migrationBuilder.DropIndex(
                name: "IX_LichThis_KyThiId",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "KyThiId",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "SoCauRieng",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "ThoiLuongRieng",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "TongDiemRieng",
                table: "LichThis");
        }
    }
}
