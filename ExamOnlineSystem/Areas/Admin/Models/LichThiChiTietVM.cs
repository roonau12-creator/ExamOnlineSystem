using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Areas.Admin.Models;

// Dữ liệu cho trang Chi tiết lịch thi (/Admin/LichThi/Details/5)
public class LichThiChiTietVM
{
    public LichThi LichThi { get; set; } = null!;

    public string TenMonHoc { get; set; } = string.Empty;
    public string TenGiaoVien { get; set; } = string.Empty;

    // Nháp / Đã hủy / Sắp diễn ra / Đang diễn ra / Đã kết thúc
    public string TrangThai { get; set; } = string.Empty;

    // Sắp diễn ra: số phút đến lúc bắt đầu; Đang diễn ra: số phút đến lúc kết thúc
    public int ConLaiPhut { get; set; }

    // Quyền thao tác của người đang xem
    public bool SuaDuoc { get; set; }
    public bool XoaDuoc { get; set; }
    public bool CongBoDuoc { get; set; }
    public bool VeNhapDuoc { get; set; }
    public bool HuyDuoc { get; set; }
    public bool KhoiPhucDuoc { get; set; }
    public bool ChiaPhongDuoc { get; set; }

    public bool PhanCongGiamKhaoDuoc { get; set; }
    public List<GiamThiVM> GiamKhaos { get; set; } = new();
    public List<GiamThiVM> UngVienGiamKhaos { get; set; } = new();

    public List<PhongThi> Phongs { get; set; } = new();
    public List<SinhVienBiLoai> BiLoais { get; set; } = new();

    public List<GiamThiVM> GiamThis { get; set; } = new();
    // Chỉ có dữ liệu khi người xem được phân công giám thị cho lịch này
    public List<GiamThiVM> UngVienGiamThis { get; set; } = new();

    public List<LopDuThiVM> Lops { get; set; } = new();
    public List<SinhVienDuThiVM> SinhViens { get; set; } = new();

    public int KhungGioPhut => (int)Math.Round((LichThi.ThoiGianKetThuc - LichThi.ThoiGianBatDau).TotalMinutes);
}

public class LopDuThiVM
{
    public int Id { get; set; }
    public string MaLop { get; set; } = string.Empty;
    public string TenLop { get; set; } = string.Empty;
    public string TenKhoa { get; set; } = string.Empty;
    public int SoSinhVien { get; set; }
}

public class SinhVienDuThiVM
{
    public int Id { get; set; } // SinhVienDuThiId
    public int? SoBaoDanh { get; set; }
    public int? PhongThiId { get; set; }
    public string? MaPhong { get; set; }
    public bool ThemThuCong { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public DateOnly NgaySinh { get; set; }
    public bool GioiTinh { get; set; }
    public string MaLop { get; set; } = string.Empty;
    public string TenLop { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;

    // 0: Chưa thi, 1: Đang làm bài, 2: Đã nộp bài
    public int TrangThai { get; set; }
    public DateTime? ThoiGianBatDau { get; set; }
    public DateTime? ThoiGianNopBai { get; set; }
    public double? Diem { get; set; }
}
