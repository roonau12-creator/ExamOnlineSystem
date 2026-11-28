using ExamOnlineSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Data;

// Dùng ApplicationUser làm user của Identity: các cột mới nằm trong bảng AspNetUsers, truy cập qua DbSet Users
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
        
    }
    public DbSet<Khoa> Khoas { get; set; }
    public DbSet<NamHoc> NamHocs { get; set; }
    public DbSet<LopHocPhan> LopHocPhans { get; set; }
    public DbSet<LopHocPhanGiaoVien> LopHocPhanGiaoViens { get; set; }
    public DbSet<LopHocPhanSinhVien> LopHocPhanSinhViens { get; set; }
    public DbSet<BoMon> BoMons { get; set; }
    public DbSet<MonHoc> MonHocs { get; set; }
    public DbSet<HocPhan> HocPhans { get; set; }
    public DbSet<Lop> Lops { get; set; }
    public DbSet<SinhVien> SinhViens { get; set; }
    public DbSet<GiaoVien>GiaoViens { get; set; }
    public DbSet<DanhMucCauHoi>  DanhMucCauHois { get; set; }
    public DbSet<CauHoi> CauHois { get; set; }
    public DbSet<MucDoKho> MucDoKhos { get; set; }
    public DbSet<DapAn>  DapAns { get; set; }
    public DbSet<DeThi> DeThis { get; set; }
    public DbSet<CauHoiDeThi>  CauHoiDeThis { get; set; }
    public DbSet<LichThi> LichThis { get; set; }
    public DbSet<KyThi> KyThis { get; set; }
    public DbSet<LichThiLop> LichThiLops { get; set; }
    public DbSet<GiamThiLichThi> GiamThiLichThis { get; set; }
    public DbSet<SinhVienDuThi> SinhVienDuThis { get; set; }
    public DbSet<SinhVienBiLoai> SinhVienBiLoais { get; set; }
    public DbSet<PhongThi> PhongThis { get; set; }
    public DbSet<PhongLichThi> PhongLichThis { get; set; }
    public DbSet<CaThi> CaThis { get; set; }
    public DbSet<GiamKhaoLichThi> GiamKhaoLichThis { get; set; }
    public DbSet<LichSuDiem> LichSuDiems { get; set; }
    public DbSet<PhucKhao> PhucKhaos { get; set; }
    public DbSet<PhucKhaoBuoc> PhucKhaoBuocs { get; set; }
    public DbSet<LanThi> LanThis { get; set; }
    public DbSet<NhatKyThi> NhatKyThis { get; set; }
    public DbSet<AnhGiamSat> AnhGiamSats { get; set; }
    public DbSet<CauHoiLanThi> CauHoiLanThis { get; set; }
    public DbSet<DapAnLanThi> DapAnLanThis { get; set; }
    public DbSet<BaiLam> BaiLams { get; set; }
    public DbSet<DapAnDaChon> DapAnDaChons { get; set; }
    public DbSet<WebsiteVisits>  WebsiteVisits { get; set; }
    public DbSet<LichSuDangNhap> LichSuDangNhaps { get; set; }
    public DbSet<DangNhapThatBai> DangNhapThatBais { get; set; }
    public DbSet<IpBiChan> IpBiChans { get; set; }
    public DbSet<CanhBaoIp> CanhBaoIps { get; set; }
    public DbSet<ThongBao> ThongBaos { get; set; }
    // Mọi cột DateTime lưu giờ UTC (xem UtcDateTimeConverter)
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Thông báo: danh sách theo người nhận, mới nhất trước; khóa chống trùng cho thông báo tự sinh
        modelBuilder.Entity<ThongBao>().HasIndex(t => new { t.ApplicationUserId, t.DaXoa, t.NgayTao });
        modelBuilder.Entity<ThongBao>().HasIndex(t => new { t.ApplicationUserId, t.Khoa })
            .IsUnique().HasFilter("[Khoa] IS NOT NULL");
        // MoTa không bắt buộc trên form nhưng cột DB giữ NOT NULL như migration đã tạo
        modelBuilder.Entity<MonHoc>().Property(m => m.MoTa).IsRequired();
        modelBuilder.Entity<MonHoc>().Property(m => m.TenTiengAnh).IsRequired().HasDefaultValue(string.Empty);
        modelBuilder.Entity<DanhMucCauHoi>().Property(d => d.MoTa).IsRequired();

        // Mức độ khó: 4 mức ban đầu giữ đúng Id của dữ liệu cũ (CauHoi.MucDo = 1..4).
        // Mức đang có câu hỏi thì không xóa được
        modelBuilder.Entity<MucDoKho>().HasIndex(m => m.TenMucDo).IsUnique();
        modelBuilder.Entity<MucDoKho>().HasData(
            new MucDoKho { Id = 1, TenMucDo = "Dễ", MauSac = "success", ThuTu = 1, HeSoDiem = 1 },
            new MucDoKho { Id = 2, TenMucDo = "Trung bình", MauSac = "info", ThuTu = 2, HeSoDiem = 1.5 },
            new MucDoKho { Id = 3, TenMucDo = "Khó", MauSac = "warning", ThuTu = 3, HeSoDiem = 2 },
            new MucDoKho { Id = 4, TenMucDo = "Rất khó", MauSac = "danger", ThuTu = 4, HeSoDiem = 2.5 });
        modelBuilder.Entity<CauHoi>().HasOne<MucDoKho>().WithMany().HasForeignKey(c => c.MucDo).OnDelete(DeleteBehavior.Restrict);

        // Mã đề thi không được trùng
        modelBuilder.Entity<DeThi>().HasIndex(d => d.MaDeThi).IsUnique();

        // Năm học: mã năm học không được trùng, GhiChu không bắt buộc nhưng cột giữ NOT NULL
        modelBuilder.Entity<NamHoc>().HasIndex(n => n.MaNamHoc).IsUnique();
        modelBuilder.Entity<NamHoc>().Property(n => n.GhiChu).IsRequired().HasDefaultValue(string.Empty);

        // Lớp học phần: mã không được trùng; không xóa được học phần / năm học đang có lớp học phần.
        // Phân công giảng viên và sinh viên bị xóa theo khi xóa lớp học phần, nhưng không xóa
        // bản ghi giảng viên / sinh viên gốc. Một giảng viên / sinh viên chỉ xuất hiện 1 lần trong 1 lớp.
        modelBuilder.Entity<LopHocPhan>().HasIndex(l => l.MaLopHocPhan).IsUnique();
        modelBuilder.Entity<LopHocPhan>().Property(l => l.GhiChu).IsRequired().HasDefaultValue(string.Empty);
        modelBuilder.Entity<LopHocPhan>().HasOne(l => l.HocPhan).WithMany().HasForeignKey(l => l.HocPhanId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LopHocPhan>().HasOne(l => l.NamHoc).WithMany().HasForeignKey(l => l.NamHocId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LopHocPhan>().HasIndex(l => new { l.NamHocId, l.HocKy });

        modelBuilder.Entity<LopHocPhanGiaoVien>().HasOne(x => x.LopHocPhan).WithMany(l => l.LopHocPhanGiaoViens).HasForeignKey(x => x.LopHocPhanId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<LopHocPhanGiaoVien>().HasOne(x => x.GiaoVien).WithMany().HasForeignKey(x => x.GiaoVienId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LopHocPhanGiaoVien>().HasIndex(x => new { x.LopHocPhanId, x.GiaoVienId }).IsUnique();

        modelBuilder.Entity<LopHocPhanSinhVien>().HasOne(x => x.LopHocPhan).WithMany(l => l.LopHocPhanSinhViens).HasForeignKey(x => x.LopHocPhanId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<LopHocPhanSinhVien>().HasOne(x => x.SinhVien).WithMany().HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<LopHocPhanSinhVien>().HasIndex(x => new { x.LopHocPhanId, x.SinhVienId }).IsUnique();

        // Lịch thi: không xóa được đề thi / giáo viên đang có lịch thi (tránh mất lịch thi ngầm);
        // xóa lịch thi hoặc lớp thì xóa luôn dòng lớp tham gia. Một lớp chỉ xuất hiện 1 lần trong 1 lịch thi.
        modelBuilder.Entity<LichThi>().HasOne(l => l.DeThi).WithMany().HasForeignKey(l => l.DeThiId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LichThi>().HasOne(l => l.GiaoVien).WithMany().HasForeignKey(l => l.GiaoVienId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LichThi>().HasIndex(l => l.ThoiGianBatDau);
        // Kỳ thi: còn ca thi thì không xóa được; môn học đang có kỳ thi cũng vậy
        modelBuilder.Entity<LichThi>().HasOne(l => l.KyThi).WithMany().HasForeignKey(l => l.KyThiId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<KyThi>().HasOne(k => k.MonHoc).WithMany().HasForeignKey(k => k.MonHocId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<KyThi>().HasOne(k => k.NguoiTao).WithMany().HasForeignKey(k => k.NguoiTaoId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<LichThiLop>().HasOne(x => x.LichThi).WithMany(l => l.LichThiLops).HasForeignKey(x => x.LichThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<LichThiLop>().HasIndex(x => new { x.LichThiId, x.LopId }).IsUnique();

        // Giám thị: mỗi tài khoản chỉ được phân công một lần cho một lịch thi; xóa lịch hoặc tài khoản thì xóa phân công
        modelBuilder.Entity<GiamThiLichThi>().HasOne(x => x.LichThi).WithMany().HasForeignKey(x => x.LichThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<GiamThiLichThi>().HasOne(x => x.ApplicationUser).WithMany().HasForeignKey(x => x.ApplicationUserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<GiamThiLichThi>().HasIndex(x => new { x.LichThiId, x.ApplicationUserId }).IsUnique();

        // Sinh viên dự thi: mỗi sinh viên chỉ có một bản ghi trong một lịch thi
        modelBuilder.Entity<SinhVienDuThi>().HasOne(x => x.LichThi).WithMany().HasForeignKey(x => x.LichThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SinhVienDuThi>().HasOne(x => x.SinhVien).WithMany().HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SinhVienDuThi>().HasIndex(x => new { x.LichThiId, x.SinhVienId }).IsUnique();

        // Phòng thi, ca thi. Phòng đang gắn với lịch thi thì không xóa được; xóa ca chỉ làm lịch mất nhãn ca
        modelBuilder.Entity<PhongThi>().HasIndex(x => x.MaPhong).IsUnique();
        modelBuilder.Entity<CaThi>().HasIndex(x => x.TenCa).IsUnique();
        modelBuilder.Entity<LichThi>().HasOne(l => l.CaThi).WithMany().HasForeignKey(l => l.CaThiId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<PhongLichThi>().HasOne(x => x.LichThi).WithMany(l => l.PhongLichThis).HasForeignKey(x => x.LichThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<PhongLichThi>().HasOne(x => x.PhongThi).WithMany().HasForeignKey(x => x.PhongThiId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PhongLichThi>().HasIndex(x => new { x.LichThiId, x.PhongThiId }).IsUnique();
        modelBuilder.Entity<SinhVienDuThi>().HasOne(x => x.PhongThi).WithMany().HasForeignKey(x => x.PhongThiId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<GiamThiLichThi>().HasOne(x => x.PhongThi).WithMany().HasForeignKey(x => x.PhongThiId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SinhVienBiLoai>().HasOne(x => x.LichThi).WithMany().HasForeignKey(x => x.LichThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SinhVienBiLoai>().HasOne(x => x.SinhVien).WithMany().HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SinhVienBiLoai>().HasIndex(x => new { x.LichThiId, x.SinhVienId }).IsUnique();
        modelBuilder.Entity<CaThi>().HasData(
            new CaThi { Id = 1, TenCa = "Ca 1", GioBatDau = new TimeOnly(7, 0), GioKetThuc = new TimeOnly(9, 0) },
            new CaThi { Id = 2, TenCa = "Ca 2", GioBatDau = new TimeOnly(9, 15), GioKetThuc = new TimeOnly(11, 15) },
            new CaThi { Id = 3, TenCa = "Ca 3", GioBatDau = new TimeOnly(13, 0), GioKetThuc = new TimeOnly(15, 0) },
            new CaThi { Id = 4, TenCa = "Ca 4", GioBatDau = new TimeOnly(15, 15), GioKetThuc = new TimeOnly(17, 15) });

        // Lần thi: gắn với SinhVienDuThi, mỗi lần thi có LanThu duy nhất trong cùng SinhVienDuThi
        modelBuilder.Entity<LanThi>().HasOne(x => x.SinhVienDuThi).WithMany().HasForeignKey(x => x.SinhVienDuThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<LanThi>().HasIndex(x => new { x.SinhVienDuThiId, x.LanThu }).IsUnique();

        // Giám sát thi: nhật ký và ảnh webcam của từng lượt thi
        modelBuilder.Entity<NhatKyThi>().HasOne(x => x.LanThi).WithMany().HasForeignKey(x => x.LanThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<NhatKyThi>().HasIndex(x => new { x.LanThiId, x.Loai, x.ThoiGian });
        modelBuilder.Entity<AnhGiamSat>().HasOne(x => x.LanThi).WithMany().HasForeignKey(x => x.LanThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AnhGiamSat>().HasIndex(x => new { x.LanThiId, x.ThoiGian });

        // Chấm thi: giám khảo của lịch thi, lịch sử điểm, phúc khảo (mỗi lượt thi một yêu cầu)
        modelBuilder.Entity<GiamKhaoLichThi>().HasOne(x => x.LichThi).WithMany().HasForeignKey(x => x.LichThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<GiamKhaoLichThi>().HasOne(x => x.ApplicationUser).WithMany().HasForeignKey(x => x.ApplicationUserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<GiamKhaoLichThi>().HasIndex(x => new { x.LichThiId, x.ApplicationUserId }).IsUnique();
        modelBuilder.Entity<LichSuDiem>().HasOne(x => x.LanThi).WithMany().HasForeignKey(x => x.LanThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<LichSuDiem>().HasOne(x => x.CauHoiLanThi).WithMany().HasForeignKey(x => x.CauHoiLanThiId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<PhucKhao>().HasOne(x => x.LanThi).WithMany().HasForeignKey(x => x.LanThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<PhucKhao>().HasIndex(x => x.LanThiId).IsUnique();
        modelBuilder.Entity<PhucKhaoBuoc>().HasOne(x => x.PhucKhao).WithMany().HasForeignKey(x => x.PhucKhaoId).OnDelete(DeleteBehavior.Cascade);

        // Câu hỏi lần thi: gắn với LanThi (Cascade) và CauHoiGoc (Restrict)
        modelBuilder.Entity<CauHoiLanThi>().HasOne(x => x.LanThi).WithMany().HasForeignKey(x => x.LanThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<CauHoiLanThi>().HasOne(x => x.CauHoiGoc).WithMany().HasForeignKey(x => x.CauHoiGocId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CauHoiLanThi>().HasIndex(x => new { x.LanThiId, x.ThuTu }).IsUnique();

        // Đáp án lần thi: gắn với CauHoiLanThi (Cascade) và DapAnGoc (Restrict)
        modelBuilder.Entity<DapAnLanThi>().HasOne(x => x.CauHoiLanThi).WithMany().HasForeignKey(x => x.CauHoiLanThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<DapAnLanThi>().HasOne(x => x.DapAnGoc).WithMany().HasForeignKey(x => x.DapAnGocId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DapAnLanThi>().HasIndex(x => new { x.CauHoiLanThiId, x.ThuTu }).IsUnique();

        // Bài làm: mỗi câu hỏi trong một lần thi chỉ có một bài làm
        modelBuilder.Entity<BaiLam>().HasOne(x => x.LanThi).WithMany().HasForeignKey(x => x.LanThiId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<BaiLam>().HasOne(x => x.CauHoiLanThi).WithMany().HasForeignKey(x => x.CauHoiLanThiId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<BaiLam>().HasIndex(x => new { x.LanThiId, x.CauHoiLanThiId }).IsUnique();

        // Đáp án đã chọn: gắn với BaiLam và DapAnLanThi, không chọn trùng cùng một đáp án
        modelBuilder.Entity<DapAnDaChon>().HasOne(x => x.BaiLam).WithMany().HasForeignKey(x => x.BaiLamId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<DapAnDaChon>().HasOne(x => x.DapAnLanThi).WithMany().HasForeignKey(x => x.DapAnLanThiId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<DapAnDaChon>().HasIndex(x => new { x.BaiLamId, x.DapAnLanThiId }).IsUnique();

        // Khoa công tác của người dùng: xóa khoa thì người dùng chỉ mất liên kết, không bị xóa theo
        modelBuilder.Entity<ApplicationUser>()
            .HasOne<Khoa>()
            .WithMany()
            .HasForeignKey(u => u.KhoaId)
            .OnDelete(DeleteBehavior.SetNull);
        // SQL Server không cho một lệnh xóa đi tới cùng một bảng bằng hai đường cascade (lỗi 1785),
        // nên mỗi cặp đường trùng chỉ giữ một. Dòng con vẫn bị xóa qua đường còn lại (NO ACTION được kiểm tra
        // sau khi cascade xong); nếu dữ liệu lệch (vd MonHoc.KhoaId khác khoa của bộ môn) thì DB chặn lệnh xóa.
        // Xem thêm BaiLam -> CauHoiLanThi và DapAnDaChon -> DapAnLanThi ở trên.
        // Khoa -> Lop -> SinhVien
        modelBuilder.Entity<SinhVien>().HasOne(x => x.Khoa).WithMany().HasForeignKey(x => x.KhoaId).OnDelete(DeleteBehavior.NoAction);
        // Khoa -> BoMon -> MonHoc -> HocPhan
        modelBuilder.Entity<MonHoc>().HasOne(x => x.Khoa).WithMany().HasForeignKey(x => x.KhoaId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<HocPhan>().HasOne(x => x.Khoa).WithMany().HasForeignKey(x => x.KhoaId).OnDelete(DeleteBehavior.NoAction);
        // BoMon -> MonHoc -> (DanhMucCauHoi -> CauHoi, DeThi); giảng viên còn câu hỏi / đề thi thì không xóa được
        modelBuilder.Entity<CauHoi>().HasOne(x => x.GiaoVien).WithMany().HasForeignKey(x => x.GiaoVienId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<DeThi>().HasOne(x => x.GiaoVien).WithMany().HasForeignKey(x => x.GiaoVienId).OnDelete(DeleteBehavior.NoAction);
        // MonHoc -> DanhMucCauHoi -> CauHoi -> CauHoiDeThi; DeThiService xóa CauHoiDeThi trước khi xóa đề
        modelBuilder.Entity<CauHoiDeThi>().HasOne(x => x.DeThi).WithMany().HasForeignKey(x => x.DeThiId).OnDelete(DeleteBehavior.NoAction);

        // Lịch sử đăng nhập: xóa tài khoản thì xóa theo; thống kê lọc theo thời gian
        modelBuilder.Entity<LichSuDangNhap>().HasOne(x => x.ApplicationUser).WithMany().HasForeignKey(x => x.ApplicationUserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<LichSuDangNhap>().HasIndex(x => x.ThoiGian);

        // Bảo mật: lọc theo thời gian; mỗi IP chỉ bị chặn một dòng, mỗi đợt cảnh báo chỉ lưu một dòng
        modelBuilder.Entity<DangNhapThatBai>().HasIndex(x => x.ThoiGian);
        modelBuilder.Entity<IpBiChan>().HasIndex(x => x.IpAddress).IsUnique();
        modelBuilder.Entity<CanhBaoIp>().HasIndex(x => new { x.IpAddress, x.Loai, x.BatDau }).IsUnique();
        modelBuilder.Entity<CanhBaoIp>().HasIndex(x => x.LanCuoi);

        // 10 năm học mẫu: 2020-2021 .. 2029-2030; năm học hiện tại là 2026-2027
        modelBuilder.Entity<NamHoc>().HasData(
            Enumerable.Range(0, 10).Select(i =>
            {
                var namBatDau = 2020 + i;
                return new NamHoc
                {
                    Id = i + 1,
                    MaNamHoc = $"{namBatDau}-{namBatDau + 1}",
                    TenNamHoc = $"Năm học {namBatDau} - {namBatDau + 1}",
                    NgayBatDau = new DateOnly(namBatDau, 9, 1),
                    NgayKetThuc = new DateOnly(namBatDau + 1, 8, 31),
                    LaNamHienTai = namBatDau == 2026,
                    GhiChu = namBatDau < 2026
                        ? "Đã kết thúc"
                        : namBatDau == 2026
                            ? "Năm học hiện hành"
                            : "Dự kiến"
                };
            }).ToArray());

        modelBuilder.Entity<Khoa>().HasData(
            new Khoa
            {
                Id = 1, MaKhoa = "12345", TenKhoa = "Hạ tầng kỹ thuật", SoThuTu = 1
            },
            new Khoa
            {
                Id = 2,MaKhoa = "45678",TenKhoa = "Kỹ thuật xây dựng", SoThuTu = 2
            }
        );
    }
}
