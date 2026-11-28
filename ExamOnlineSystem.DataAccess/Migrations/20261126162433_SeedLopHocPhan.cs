using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExamOnlineSystem.Migrations;

/// <inheritdoc />
public partial class SeedLopHocPhan : Migration
{
    // 10 lớp học phần mẫu của năm học 2026-2027 (7 lớp học kỳ 1, 2 lớp học kỳ 2, 1 lớp học kỳ hè).
    // Mã lớp theo quy ước <MaHocPhan>.<số nhóm>, tên lớp theo quy ước "<Tên học phần> - Nhóm <n>".
    private static readonly string[] MaLopHocPhanMau =
    {
        "CSDL01.01",
        "CSDL01.02",
        "LTHDT01.01",
        "CTDL01.01",
        "MANGMT01.01",
        "TIENGANH01.01",
        "TCC01.01",
        "ATTT01.01",
        "CNPM01.01",
        "THDC01.01"
    };

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Học phần không được seed bằng migration nên không thể chèn HocPhanId cứng:
        // tra Id qua MaHocPhan / MaNamHoc và chỉ chèn lớp nào có đủ học phần + năm học.
        // NOT EXISTS để chạy lại không vi phạm unique index trên MaLopHocPhan.
        // Chuỗi tiếng Việt phải có tiền tố N, nếu không SQL Server làm mất dấu.
        migrationBuilder.Sql(
            """
            INSERT INTO [LopHocPhans]
                ([MaLopHocPhan], [TenLopHocPhan], [HocPhanId], [NamHocId], [HocKy], [SiSoToiDa], [GhiChu], [NgayTao])
            SELECT m.ma, m.ten, hp.[Id], nh.[Id], m.hocky, m.siso, m.ghichu, '2026-11-25T00:00:00'
            FROM (VALUES
                (N'CSDL01.01',     N'Cơ sở dữ liệu - Nhóm 1',                  N'CSDL01',     N'2026-2027', 1, 60, N'Dữ liệu mẫu'),
                (N'CSDL01.02',     N'Cơ sở dữ liệu - Nhóm 2',                  N'CSDL01',     N'2026-2027', 1, 60, N'Dữ liệu mẫu'),
                (N'LTHDT01.01',    N'Lập trình hướng đối tượng - Nhóm 1',      N'LTHDT01',    N'2026-2027', 1, 50, N'Dữ liệu mẫu'),
                (N'CTDL01.01',     N'Cấu trúc dữ liệu và giải thuật - Nhóm 1', N'CTDL01',     N'2026-2027', 1, 55, N'Dữ liệu mẫu'),
                (N'MANGMT01.01',   N'Mạng máy tính - Nhóm 1',                  N'MANGMT01',   N'2026-2027', 1, 45, N'Dữ liệu mẫu'),
                (N'TIENGANH01.01', N'Tiếng Anh 1 - Nhóm 1',                    N'TIENGANH01', N'2026-2027', 1, 40, N'Dữ liệu mẫu'),
                (N'TCC01.01',      N'Toán cao cấp A1 - Nhóm 1',                N'TCC01',      N'2026-2027', 1, 80, N'Dữ liệu mẫu'),
                (N'ATTT01.01',     N'An toàn thông tin - Nhóm 1',              N'ATTT01',     N'2026-2027', 2, 50, N'Dữ liệu mẫu'),
                (N'CNPM01.01',     N'Công nghệ phần mềm - Nhóm 1',             N'CNPM01',     N'2026-2027', 2, 50, N'Dữ liệu mẫu'),
                (N'THDC01.01',     N'Tin học đại cương - Nhóm 1',              N'THDC01',     N'2026-2027', 3, 30, N'Lớp học kỳ hè - dữ liệu mẫu')
            ) AS m (ma, ten, mahp, manh, hocky, siso, ghichu)
            JOIN [HocPhans] hp ON hp.[MaHocPhan] = m.mahp
            JOIN [NamHocs]  nh ON nh.[MaNamHoc]  = m.manh
            WHERE NOT EXISTS (
                SELECT 1 FROM [LopHocPhans] l WHERE l.[MaLopHocPhan] = m.ma
            );
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Phân công giảng viên / sinh viên của các lớp này bị xóa theo (FK cascade).
        foreach (var ma in MaLopHocPhanMau)
        {
            migrationBuilder.DeleteData(
                table: "LopHocPhans",
                keyColumn: "MaLopHocPhan",
                keyColumnType: "nvarchar(50)",
                keyValue: ma);
        }
    }
}
