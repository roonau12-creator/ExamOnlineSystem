using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExamOnlineSystem.Migrations
{
    /// <inheritdoc />
    public partial class GiamThiLichThi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GiamThiLichThis",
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
                    table.PrimaryKey("PK_GiamThiLichThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GiamThiLichThis_AspNetUsers_ApplicationUserId",
                        column: x => x.ApplicationUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GiamThiLichThis_LichThis_LichThiId",
                        column: x => x.LichThiId,
                        principalTable: "LichThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GiamThiLichThis_ApplicationUserId",
                table: "GiamThiLichThis",
                column: "ApplicationUserId");

            migrationBuilder.CreateIndex(
                name: "IX_GiamThiLichThis_LichThiId_ApplicationUserId",
                table: "GiamThiLichThis",
                columns: new[] { "LichThiId", "ApplicationUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GiamThiLichThis");
        }
    }
}
