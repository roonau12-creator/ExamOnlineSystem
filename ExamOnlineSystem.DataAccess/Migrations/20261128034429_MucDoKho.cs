using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ExamOnlineSystem.Migrations
{
    /// <inheritdoc />
    public partial class MucDoKho : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MucDoKhos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenMucDo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MauSac = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false),
                    HeSoDiem = table.Column<double>(type: "float", nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MucDoKhos", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "MucDoKhos",
                columns: new[] { "Id", "HeSoDiem", "MauSac", "MoTa", "TenMucDo", "ThuTu" },
                values: new object[,]
                {
                    { 1, 1.0, "success", null, "Dễ", 1 },
                    { 2, 1.5, "info", null, "Trung bình", 2 },
                    { 3, 2.0, "warning", null, "Khó", 3 },
                    { 4, 2.5, "danger", null, "Rất khó", 4 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CauHois_MucDo",
                table: "CauHois",
                column: "MucDo");

            migrationBuilder.CreateIndex(
                name: "IX_MucDoKhos_TenMucDo",
                table: "MucDoKhos",
                column: "TenMucDo",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CauHois_MucDoKhos_MucDo",
                table: "CauHois",
                column: "MucDo",
                principalTable: "MucDoKhos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CauHois_MucDoKhos_MucDo",
                table: "CauHois");

            migrationBuilder.DropTable(
                name: "MucDoKhos");

            migrationBuilder.DropIndex(
                name: "IX_CauHois_MucDo",
                table: "CauHois");
        }
    }
}
