namespace ExamOnlineSystem.Models.ViewModels;

// Thống kê lượt truy cập website. Ngày / tuần / tháng / năm tính theo giờ của máy chủ,
// tuần bắt đầu từ thứ Hai. "Khách" là số địa chỉ IP khác nhau trong kỳ.
public enum KieuThongKeTruyCap
{
    Ngay,
    Tuan,
    Thang,
    Nam
}

public class ThongKeTruyCapVM
{
    public KieuThongKeTruyCap Kieu { get; set; }
    public DateTime CapNhatLuc { get; set; }   // UTC

    // Bốn kỳ hiện tại, không phụ thuộc kiểu đang xem
    public SoLieuTruyCapVM HomNay { get; set; } = new();
    public SoLieuTruyCapVM TuanNay { get; set; } = new();
    public SoLieuTruyCapVM ThangNay { get; set; } = new();
    public SoLieuTruyCapVM NamNay { get; set; } = new();

    public int TongLuotTruyCap { get; set; }
    public DateTime? GhiNhanTuLuc { get; set; }   // UTC; null khi chưa có dữ liệu

    // Các mốc của kiểu đang xem, cũ trước mới sau
    public List<MocTruyCapVM> Mocs { get; set; } = new();
    public SoLieuTruyCapVM TrongKhoang { get; set; } = new();

    // Các trang nhiều lượt nhất trong cùng khoảng với Mocs, nhiều trước ít sau
    public List<TrangTruyCapVM> TrangPhoBien { get; set; } = new();
    public int SoTrangDuocTruyCap { get; set; }

    // Phân bố lượt truy cập trong cùng khoảng với Mocs, nhiều trước ít sau
    public List<NhomTruyCapVM> TheoThietBi { get; set; } = new();
    public List<NhomTruyCapVM> TheoTrinhDuyet { get; set; } = new();
    public List<NhomTruyCapVM> TheoHeDieuHanh { get; set; } = new();
}

public class NhomTruyCapVM
{
    public string Ten { get; set; } = "";
    public int SoLuot { get; set; }
}

public class TrangTruyCapVM : SoLieuTruyCapVM
{
    public string DuongDan { get; set; } = "";
}

public class SoLieuTruyCapVM
{
    public int SoLuot { get; set; }
    public int SoKhach { get; set; }
}

public class MocTruyCapVM : SoLieuTruyCapVM
{
    public string Nhan { get; set; } = "";        // nhãn ngắn dưới cột
    public string NhanPhu { get; set; } = "";     // dòng nhãn thứ hai (tháng / năm)
    public string NhanDayDu { get; set; } = "";
    public bool LaHienTai { get; set; }
}
