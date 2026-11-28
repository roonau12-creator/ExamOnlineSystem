using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExamOnlineSystem.Migrations
{
    /// <inheritdoc />
    public partial class QuyTacKyThi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Giá trị mặc định cho kỳ thi đã có giữ đúng cách chấm và quy tắc trước đây:
            // đạt từ 5 điểm, thi 1 lượt, rời tab một lần là đình chỉ
            migrationBuilder.AddColumn<bool>(
                name: "ChanSaoChep",
                table: "LichThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "DiemDat",
                table: "LichThis",
                type: "float",
                nullable: false,
                defaultValue: 5.0);

            migrationBuilder.AddColumn<bool>(
                name: "KiemTraRoiTab",
                table: "LichThis",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "MatKhauThi",
                table: "LichThis",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NoiQuy",
                table: "LichThis",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SoLanCanhBaoRoiTab",
                table: "LichThis",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SoLanThiToiDa",
                table: "LichThis",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "TronCauHoi",
                table: "LichThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "TronDapAn",
                table: "LichThis",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SoLanRoiTab",
                table: "LanThis",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChanSaoChep",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "DiemDat",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "KiemTraRoiTab",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "MatKhauThi",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "NoiQuy",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "SoLanCanhBaoRoiTab",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "SoLanThiToiDa",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "TronCauHoi",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "TronDapAn",
                table: "LichThis");

            migrationBuilder.DropColumn(
                name: "SoLanRoiTab",
                table: "LanThis");
        }
    }
}
