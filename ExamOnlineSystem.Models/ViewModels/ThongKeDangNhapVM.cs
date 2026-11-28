namespace ExamOnlineSystem.Models.ViewModels;

// Thống kê sinh viên đăng nhập. Kỳ (ngày / tuần / tháng / năm) tính giống thống kê lượt truy cập.
public class ThongKeDangNhapVM
{
    public KieuThongKeTruyCap Kieu { get; set; }
    public DateTime CapNhatLuc { get; set; }   // UTC

    // Bốn kỳ hiện tại, không phụ thuộc kiểu đang xem
    public SoLieuDangNhapVM HomNay { get; set; } = new();
    public SoLieuDangNhapVM TuanNay { get; set; } = new();
    public SoLieuDangNhapVM ThangNay { get; set; } = new();
    public SoLieuDangNhapVM NamNay { get; set; } = new();

    public DateTime? GhiNhanTuLuc { get; set; }   // UTC; null khi chưa có lịch sử

    // Các mốc của kiểu đang xem, cũ trước mới sau
    public List<MocDangNhapVM> Mocs { get; set; } = new();
    public SoLieuDangNhapVM TrongKhoang { get; set; } = new();

    // Toàn bộ sinh viên, đăng nhập nhiều trong khoảng đứng trước
    public List<SinhVienDangNhapVM> SinhViens { get; set; } = new();
    public int TongSinhVien => SinhViens.Count;
    public int SoChuaTungDangNhap => SinhViens.Count(s => s.LanDangNhapCuoi == null);
}

public class SoLieuDangNhapVM
{
    public int SoLanDangNhap { get; set; }
    public int SoSinhVien { get; set; }   // số sinh viên khác nhau
}

public class MocDangNhapVM : SoLieuDangNhapVM
{
    public string Nhan { get; set; } = "";
    public string NhanPhu { get; set; } = "";
    public string NhanDayDu { get; set; } = "";
    public bool LaHienTai { get; set; }
}

public class SinhVienDangNhapVM
{
    public int SinhVienId { get; set; }
    public string MaSinhVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TenLop { get; set; } = "";
    public int SoLanDangNhap { get; set; }   // trong khoảng đang xem
    // UTC; lấy từ tài khoản nên gồm cả những lần trước khi có bảng lịch sử
    public DateTime? LanDangNhapCuoi { get; set; }
}
