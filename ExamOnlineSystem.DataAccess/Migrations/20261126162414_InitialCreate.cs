using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ExamOnlineSystem.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Khoas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaKhoa = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TenKhoa = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SoThuTu = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Khoas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NamHocs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaNamHoc = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenNamHoc = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NgayBatDau = table.Column<DateOnly>(type: "date", nullable: false),
                    NgayKetThuc = table.Column<DateOnly>(type: "date", nullable: false),
                    LaNamHienTai = table.Column<bool>(type: "bit", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false, defaultValue: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NamHocs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ChucDanh = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    KhoaId = table.Column<int>(type: "int", nullable: true),
                    DangHoatDong = table.Column<bool>(type: "bit", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LanDangNhapCuoi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUsers_Khoas_KhoaId",
                        column: x => x.KhoaId,
                        principalTable: "Khoas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "BoMons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KhoaId = table.Column<int>(type: "int", nullable: false),
                    MaBoMon = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TenBoMon = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SoThuTu = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoMons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BoMons_Khoas_KhoaId",
                        column: x => x.KhoaId,
                        principalTable: "Khoas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Lops",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaLop = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TenLop = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    KhoaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lops", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Lops_Khoas_KhoaId",
                        column: x => x.KhoaId,
                        principalTable: "Khoas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GiaoViens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MaGiaoVien = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BoMonId = table.Column<int>(type: "int", nullable: false),
                    SoDienThoai = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaoViens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GiaoViens_AspNetUsers_ApplicationUserId",
                        column: x => x.ApplicationUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GiaoViens_BoMons_BoMonId",
                        column: x => x.BoMonId,
                        principalTable: "BoMons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MonHocs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KhoaId = table.Column<int>(type: "int", nullable: false),
                    BoMonId = table.Column<int>(type: "int", nullable: false),
                    MaMonHoc = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TenMonHoc = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TenTiengAnh = table.Column<string>(type: "nvarchar(max)", nullable: false, defaultValue: ""),
                    MoTa = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HinhThucThi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ThoiGianThi = table.Column<int>(type: "int", nullable: false),
                    SoThuTu = table.Column<int>(type: "int", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonHocs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MonHocs_BoMons_BoMonId",
                        column: x => x.BoMonId,
                        principalTable: "BoMons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MonHocs_Khoas_KhoaId",
                        column: x => x.KhoaId,
                        principalTable: "Khoas",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SinhViens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MaSinhVien = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgaySinh = table.Column<DateOnly>(type: "date", nullable: false),
                    GioiTinh = table.Column<bool>(type: "bit", nullable: false),
                    KhoaId = table.Column<int>(type: "int", nullable: false),
                    LopId = table.Column<int>(type: "int", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SoDienThoai = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SinhViens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SinhViens_AspNetUsers_ApplicationUserId",
                        column: x => x.ApplicationUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SinhViens_Khoas_KhoaId",
                        column: x => x.KhoaId,
                        principalTable: "Khoas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SinhViens_Lops_LopId",
                        column: x => x.LopId,
                        principalTable: "Lops",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DanhMucCauHois",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenDanhMuc = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DanhMucChaId = table.Column<int>(type: "int", nullable: true),
                    MonHocId = table.Column<int>(type: "int", nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DanhMucCauHois", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DanhMucCauHois_DanhMucCauHois_DanhMucChaId",
                        column: x => x.DanhMucChaId,
                        principalTable: "DanhMucCauHois",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DanhMucCauHois_MonHocs_MonHocId",
                        column: x => x.MonHocId,
                        principalTable: "MonHocs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DeThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaDeThi = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TenDeThi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MonHocId = table.Column<int>(type: "int", nullable: false),
                    GiaoVienId = table.Column<int>(type: "int", nullable: false),
                    ThoiLuong = table.Column<int>(type: "int", nullable: false),
                    TongDiem = table.Column<double>(type: "float", nullable: false),
                    LoaiDeThi = table.Column<int>(type: "int", nullable: false),
                    DaPhatHanh = table.Column<bool>(type: "bit", nullable: false),
                    NgayPhatHanh = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeThis_GiaoViens_GiaoVienId",
                        column: x => x.GiaoVienId,
                        principalTable: "GiaoViens",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DeThis_MonHocs_MonHocId",
                        column: x => x.MonHocId,
                        principalTable: "MonHocs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HocPhans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KhoaId = table.Column<int>(type: "int", nullable: false),
                    MonHocId = table.Column<int>(type: "int", nullable: false),
                    MaHocPhan = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TenHocPhan = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SoTinChi = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HocPhans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HocPhans_Khoas_KhoaId",
                        column: x => x.KhoaId,
                        principalTable: "Khoas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HocPhans_MonHocs_MonHocId",
                        column: x => x.MonHocId,
                        principalTable: "MonHocs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CauHois",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DanhMucCauHoiId = table.Column<int>(type: "int", nullable: false),
                    GiaoVienId = table.Column<int>(type: "int", nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LoaiCauHoi = table.Column<int>(type: "int", nullable: false),
                    MucDo = table.Column<int>(type: "int", nullable: false),
                    DiemMacDinh = table.Column<double>(type: "float", nullable: false),
                    GiaiThich = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HinhAnh = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHois", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CauHois_DanhMucCauHois_DanhMucCauHoiId",
                        column: x => x.DanhMucCauHoiId,
                        principalTable: "DanhMucCauHois",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CauHois_GiaoViens_GiaoVienId",
                        column: x => x.GiaoVienId,
                        principalTable: "GiaoViens",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LichThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenLichThi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DeThiId = table.Column<int>(type: "int", nullable: false),
                    ThoiGianBatDau = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ThoiGianKetThuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GiaoVienId = table.Column<int>(type: "int", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LichThis_DeThis_DeThiId",
                        column: x => x.DeThiId,
                        principalTable: "DeThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LichThis_GiaoViens_GiaoVienId",
                        column: x => x.GiaoVienId,
                        principalTable: "GiaoViens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LopHocPhans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaLopHocPhan = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenLopHocPhan = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    HocPhanId = table.Column<int>(type: "int", nullable: false),
                    NamHocId = table.Column<int>(type: "int", nullable: false),
                    HocKy = table.Column<int>(type: "int", nullable: false),
                    SiSoToiDa = table.Column<int>(type: "int", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false, defaultValue: ""),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LopHocPhans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LopHocPhans_HocPhans_HocPhanId",
                        column: x => x.HocPhanId,
                        principalTable: "HocPhans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LopHocPhans_NamHocs_NamHocId",
                        column: x => x.NamHocId,
                        principalTable: "NamHocs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CauHoiDeThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeThiId = table.Column<int>(type: "int", nullable: false),
                    CauHoiId = table.Column<int>(type: "int", nullable: false),
                    Diem = table.Column<double>(type: "float", nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false),
                    ThuTuDapAn = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHoiDeThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CauHoiDeThis_CauHois_CauHoiId",
                        column: x => x.CauHoiId,
                        principalTable: "CauHois",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CauHoiDeThis_DeThis_DeThiId",
                        column: x => x.DeThiId,
                        principalTable: "DeThis",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DapAns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CauHoiId = table.Column<int>(type: "int", nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DapAnDung = table.Column<bool>(type: "bit", nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DapAns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DapAns_CauHois_CauHoiId",
                        column: x => x.CauHoiId,
                        principalTable: "CauHois",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LichThiLops",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LichThiId = table.Column<int>(type: "int", nullable: false),
                    LopId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichThiLops", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LichThiLops_LichThis_LichThiId",
                        column: x => x.LichThiId,
                        principalTable: "LichThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LichThiLops_Lops_LopId",
                        column: x => x.LopId,
                        principalTable: "Lops",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SinhVienDuThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LichThiId = table.Column<int>(type: "int", nullable: false),
                    SinhVienId = table.Column<int>(type: "int", nullable: false),
                    ThoiGianBatDau = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ThoiGianNopBai = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    Diem = table.Column<double>(type: "float", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SinhVienDuThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SinhVienDuThis_LichThis_LichThiId",
                        column: x => x.LichThiId,
                        principalTable: "LichThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SinhVienDuThis_SinhViens_SinhVienId",
                        column: x => x.SinhVienId,
                        principalTable: "SinhViens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LopHocPhanGiaoViens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LopHocPhanId = table.Column<int>(type: "int", nullable: false),
                    GiaoVienId = table.Column<int>(type: "int", nullable: false),
                    VaiTro = table.Column<int>(type: "int", nullable: false),
                    NgayPhanCong = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LopHocPhanGiaoViens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LopHocPhanGiaoViens_GiaoViens_GiaoVienId",
                        column: x => x.GiaoVienId,
                        principalTable: "GiaoViens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LopHocPhanGiaoViens_LopHocPhans_LopHocPhanId",
                        column: x => x.LopHocPhanId,
                        principalTable: "LopHocPhans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LopHocPhanSinhViens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LopHocPhanId = table.Column<int>(type: "int", nullable: false),
                    SinhVienId = table.Column<int>(type: "int", nullable: false),
                    NgayDangKy = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LopHocPhanSinhViens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LopHocPhanSinhViens_LopHocPhans_LopHocPhanId",
                        column: x => x.LopHocPhanId,
                        principalTable: "LopHocPhans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LopHocPhanSinhViens_SinhViens_SinhVienId",
                        column: x => x.SinhVienId,
                        principalTable: "SinhViens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LanThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SinhVienDuThiId = table.Column<int>(type: "int", nullable: false),
                    LanThu = table.Column<int>(type: "int", nullable: false),
                    ThoiGianBatDau = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ThoiGianNopBai = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    Diem = table.Column<double>(type: "float", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LanThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LanThis_SinhVienDuThis_SinhVienDuThiId",
                        column: x => x.SinhVienDuThiId,
                        principalTable: "SinhVienDuThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CauHoiLanThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanThiId = table.Column<int>(type: "int", nullable: false),
                    CauHoiGocId = table.Column<int>(type: "int", nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LoaiCauHoi = table.Column<short>(type: "smallint", nullable: false),
                    Diem = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHoiLanThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CauHoiLanThis_CauHois_CauHoiGocId",
                        column: x => x.CauHoiGocId,
                        principalTable: "CauHois",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CauHoiLanThis_LanThis_LanThiId",
                        column: x => x.LanThiId,
                        principalTable: "LanThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BaiLams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanThiId = table.Column<int>(type: "int", nullable: false),
                    CauHoiLanThiId = table.Column<int>(type: "int", nullable: false),
                    NoiDungTraLoi = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Diem = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    NhanXet = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaiLams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BaiLams_CauHoiLanThis_CauHoiLanThiId",
                        column: x => x.CauHoiLanThiId,
                        principalTable: "CauHoiLanThis",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BaiLams_LanThis_LanThiId",
                        column: x => x.LanThiId,
                        principalTable: "LanThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DapAnLanThis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CauHoiLanThiId = table.Column<int>(type: "int", nullable: false),
                    DapAnGocId = table.Column<int>(type: "int", nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LaDapAnDung = table.Column<bool>(type: "bit", nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DapAnLanThis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DapAnLanThis_CauHoiLanThis_CauHoiLanThiId",
                        column: x => x.CauHoiLanThiId,
                        principalTable: "CauHoiLanThis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DapAnLanThis_DapAns_DapAnGocId",
                        column: x => x.DapAnGocId,
                        principalTable: "DapAns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DapAnDaChons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BaiLamId = table.Column<int>(type: "int", nullable: false),
                    DapAnLanThiId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DapAnDaChons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DapAnDaChons_BaiLams_BaiLamId",
                        column: x => x.BaiLamId,
                        principalTable: "BaiLams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DapAnDaChons_DapAnLanThis_DapAnLanThiId",
                        column: x => x.DapAnLanThiId,
                        principalTable: "DapAnLanThis",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                table: "Khoas",
                columns: new[] { "Id", "MaKhoa", "SoThuTu", "TenKhoa" },
                values: new object[,]
                {
                    { 1, "12345", 1, "Hạ tầng kỹ thuật" },
                    { 2, "45678", 2, "Kỹ thuật xây dựng" }
                });

            migrationBuilder.InsertData(
                table: "NamHocs",
                columns: new[] { "Id", "GhiChu", "LaNamHienTai", "MaNamHoc", "NgayBatDau", "NgayKetThuc", "TenNamHoc" },
                values: new object[,]
                {
                    { 1, "Đã kết thúc", false, "2020-2021", new DateOnly(2020, 9, 1), new DateOnly(2021, 8, 31), "Năm học 2020 - 2021" },
                    { 2, "Đã kết thúc", false, "2021-2022", new DateOnly(2021, 9, 1), new DateOnly(2022, 8, 31), "Năm học 2021 - 2022" },
                    { 3, "Đã kết thúc", false, "2022-2023", new DateOnly(2022, 9, 1), new DateOnly(2023, 8, 31), "Năm học 2022 - 2023" },
                    { 4, "Đã kết thúc", false, "2023-2024", new DateOnly(2023, 9, 1), new DateOnly(2024, 8, 31), "Năm học 2023 - 2024" },
                    { 5, "Đã kết thúc", false, "2024-2025", new DateOnly(2024, 9, 1), new DateOnly(2025, 8, 31), "Năm học 2024 - 2025" },
                    { 6, "Đã kết thúc", false, "2025-2026", new DateOnly(2025, 9, 1), new DateOnly(2026, 8, 31), "Năm học 2025 - 2026" },
                    { 7, "Năm học hiện hành", true, "2026-2027", new DateOnly(2026, 9, 1), new DateOnly(2027, 8, 31), "Năm học 2026 - 2027" },
                    { 8, "Dự kiến", false, "2027-2028", new DateOnly(2027, 9, 1), new DateOnly(2028, 8, 31), "Năm học 2027 - 2028" },
                    { 9, "Dự kiến", false, "2028-2029", new DateOnly(2028, 9, 1), new DateOnly(2029, 8, 31), "Năm học 2028 - 2029" },
                    { 10, "Dự kiến", false, "2029-2030", new DateOnly(2029, 9, 1), new DateOnly(2030, 8, 31), "Năm học 2029 - 2030" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_KhoaId",
                table: "AspNetUsers",
                column: "KhoaId");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BaiLams_CauHoiLanThiId",
                table: "BaiLams",
                column: "CauHoiLanThiId");

            migrationBuilder.CreateIndex(
                name: "IX_BaiLams_LanThiId_CauHoiLanThiId",
                table: "BaiLams",
                columns: new[] { "LanThiId", "CauHoiLanThiId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BoMons_KhoaId",
                table: "BoMons",
                column: "KhoaId");

            migrationBuilder.CreateIndex(
                name: "IX_CauHoiDeThis_CauHoiId",
                table: "CauHoiDeThis",
                column: "CauHoiId");

            migrationBuilder.CreateIndex(
                name: "IX_CauHoiDeThis_DeThiId",
                table: "CauHoiDeThis",
                column: "DeThiId");

            migrationBuilder.CreateIndex(
                name: "IX_CauHoiLanThis_CauHoiGocId",
                table: "CauHoiLanThis",
                column: "CauHoiGocId");

            migrationBuilder.CreateIndex(
                name: "IX_CauHoiLanThis_LanThiId_ThuTu",
                table: "CauHoiLanThis",
                columns: new[] { "LanThiId", "ThuTu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CauHois_DanhMucCauHoiId",
                table: "CauHois",
                column: "DanhMucCauHoiId");

            migrationBuilder.CreateIndex(
                name: "IX_CauHois_GiaoVienId",
                table: "CauHois",
                column: "GiaoVienId");

            migrationBuilder.CreateIndex(
                name: "IX_DanhMucCauHois_DanhMucChaId",
                table: "DanhMucCauHois",
                column: "DanhMucChaId");

            migrationBuilder.CreateIndex(
                name: "IX_DanhMucCauHois_MonHocId",
                table: "DanhMucCauHois",
                column: "MonHocId");

            migrationBuilder.CreateIndex(
                name: "IX_DapAnDaChons_BaiLamId_DapAnLanThiId",
                table: "DapAnDaChons",
                columns: new[] { "BaiLamId", "DapAnLanThiId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DapAnDaChons_DapAnLanThiId",
                table: "DapAnDaChons",
                column: "DapAnLanThiId");

            migrationBuilder.CreateIndex(
                name: "IX_DapAnLanThis_CauHoiLanThiId_ThuTu",
                table: "DapAnLanThis",
                columns: new[] { "CauHoiLanThiId", "ThuTu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DapAnLanThis_DapAnGocId",
                table: "DapAnLanThis",
                column: "DapAnGocId");

            migrationBuilder.CreateIndex(
                name: "IX_DapAns_CauHoiId",
                table: "DapAns",
                column: "CauHoiId");

            migrationBuilder.CreateIndex(
                name: "IX_DeThis_GiaoVienId",
                table: "DeThis",
                column: "GiaoVienId");

            migrationBuilder.CreateIndex(
                name: "IX_DeThis_MaDeThi",
                table: "DeThis",
                column: "MaDeThi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeThis_MonHocId",
                table: "DeThis",
                column: "MonHocId");

            migrationBuilder.CreateIndex(
                name: "IX_GiaoViens_ApplicationUserId",
                table: "GiaoViens",
                column: "ApplicationUserId");

            migrationBuilder.CreateIndex(
                name: "IX_GiaoViens_BoMonId",
                table: "GiaoViens",
                column: "BoMonId");

            migrationBuilder.CreateIndex(
                name: "IX_HocPhans_KhoaId",
                table: "HocPhans",
                column: "KhoaId");

            migrationBuilder.CreateIndex(
                name: "IX_HocPhans_MonHocId",
                table: "HocPhans",
                column: "MonHocId");

            migrationBuilder.CreateIndex(
                name: "IX_LanThis_SinhVienDuThiId_LanThu",
                table: "LanThis",
                columns: new[] { "SinhVienDuThiId", "LanThu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LichThiLops_LichThiId_LopId",
                table: "LichThiLops",
                columns: new[] { "LichThiId", "LopId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LichThiLops_LopId",
                table: "LichThiLops",
                column: "LopId");

            migrationBuilder.CreateIndex(
                name: "IX_LichThis_DeThiId",
                table: "LichThis",
                column: "DeThiId");

            migrationBuilder.CreateIndex(
                name: "IX_LichThis_GiaoVienId",
                table: "LichThis",
                column: "GiaoVienId");

            migrationBuilder.CreateIndex(
                name: "IX_LichThis_ThoiGianBatDau",
                table: "LichThis",
                column: "ThoiGianBatDau");

            migrationBuilder.CreateIndex(
                name: "IX_LopHocPhanGiaoViens_GiaoVienId",
                table: "LopHocPhanGiaoViens",
                column: "GiaoVienId");

            migrationBuilder.CreateIndex(
                name: "IX_LopHocPhanGiaoViens_LopHocPhanId_GiaoVienId",
                table: "LopHocPhanGiaoViens",
                columns: new[] { "LopHocPhanId", "GiaoVienId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LopHocPhans_HocPhanId",
                table: "LopHocPhans",
                column: "HocPhanId");

            migrationBuilder.CreateIndex(
                name: "IX_LopHocPhans_MaLopHocPhan",
                table: "LopHocPhans",
                column: "MaLopHocPhan",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LopHocPhans_NamHocId_HocKy",
                table: "LopHocPhans",
                columns: new[] { "NamHocId", "HocKy" });

            migrationBuilder.CreateIndex(
                name: "IX_LopHocPhanSinhViens_LopHocPhanId_SinhVienId",
                table: "LopHocPhanSinhViens",
                columns: new[] { "LopHocPhanId", "SinhVienId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LopHocPhanSinhViens_SinhVienId",
                table: "LopHocPhanSinhViens",
                column: "SinhVienId");

            migrationBuilder.CreateIndex(
                name: "IX_Lops_KhoaId",
                table: "Lops",
                column: "KhoaId");

            migrationBuilder.CreateIndex(
                name: "IX_MonHocs_BoMonId",
                table: "MonHocs",
                column: "BoMonId");

            migrationBuilder.CreateIndex(
                name: "IX_MonHocs_KhoaId",
                table: "MonHocs",
                column: "KhoaId");

            migrationBuilder.CreateIndex(
                name: "IX_NamHocs_MaNamHoc",
                table: "NamHocs",
                column: "MaNamHoc",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SinhVienDuThis_LichThiId_SinhVienId",
                table: "SinhVienDuThis",
                columns: new[] { "LichThiId", "SinhVienId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SinhVienDuThis_SinhVienId",
                table: "SinhVienDuThis",
                column: "SinhVienId");

            migrationBuilder.CreateIndex(
                name: "IX_SinhViens_ApplicationUserId",
                table: "SinhViens",
                column: "ApplicationUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SinhViens_KhoaId",
                table: "SinhViens",
                column: "KhoaId");

            migrationBuilder.CreateIndex(
                name: "IX_SinhViens_LopId",
                table: "SinhViens",
                column: "LopId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "CauHoiDeThis");

            migrationBuilder.DropTable(
                name: "DapAnDaChons");

            migrationBuilder.DropTable(
                name: "LichThiLops");

            migrationBuilder.DropTable(
                name: "LopHocPhanGiaoViens");

            migrationBuilder.DropTable(
                name: "LopHocPhanSinhViens");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "BaiLams");

            migrationBuilder.DropTable(
                name: "DapAnLanThis");

            migrationBuilder.DropTable(
                name: "LopHocPhans");

            migrationBuilder.DropTable(
                name: "CauHoiLanThis");

            migrationBuilder.DropTable(
                name: "DapAns");

            migrationBuilder.DropTable(
                name: "HocPhans");

            migrationBuilder.DropTable(
                name: "NamHocs");

            migrationBuilder.DropTable(
                name: "LanThis");

            migrationBuilder.DropTable(
                name: "CauHois");

            migrationBuilder.DropTable(
                name: "SinhVienDuThis");

            migrationBuilder.DropTable(
                name: "DanhMucCauHois");

            migrationBuilder.DropTable(
                name: "LichThis");

            migrationBuilder.DropTable(
                name: "SinhViens");

            migrationBuilder.DropTable(
                name: "DeThis");

            migrationBuilder.DropTable(
                name: "Lops");

            migrationBuilder.DropTable(
                name: "GiaoViens");

            migrationBuilder.DropTable(
                name: "MonHocs");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "BoMons");

            migrationBuilder.DropTable(
                name: "Khoas");
        }
    }
}
