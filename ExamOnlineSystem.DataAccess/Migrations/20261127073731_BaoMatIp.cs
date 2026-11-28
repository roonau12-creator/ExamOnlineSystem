using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExamOnlineSystem.Migrations
{
    /// <inheritdoc />
    public partial class BaoMatIp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CanhBaoIps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Loai = table.Column<int>(type: "int", nullable: false),
                    BatDau = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LanCuoi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CaoNhat = table.Column<int>(type: "int", nullable: false),
                    SoGiay = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CanhBaoIps", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DangNhapThatBais",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ThoiGian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    LyDo = table.Column<int>(type: "int", nullable: false),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DangNhapThatBais", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IpBiChans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    LyDo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ChanLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HetHanLuc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiChan = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpBiChans", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CanhBaoIps_IpAddress_Loai_BatDau",
                table: "CanhBaoIps",
                columns: new[] { "IpAddress", "Loai", "BatDau" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CanhBaoIps_LanCuoi",
                table: "CanhBaoIps",
                column: "LanCuoi");

            migrationBuilder.CreateIndex(
                name: "IX_DangNhapThatBais_ThoiGian",
                table: "DangNhapThatBais",
                column: "ThoiGian");

            migrationBuilder.CreateIndex(
                name: "IX_IpBiChans_IpAddress",
                table: "IpBiChans",
                column: "IpAddress",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CanhBaoIps");

            migrationBuilder.DropTable(
                name: "DangNhapThatBais");

            migrationBuilder.DropTable(
                name: "IpBiChans");
        }
    }
}
