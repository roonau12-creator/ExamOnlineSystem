namespace ExamOnlineSystem.Models.ViewModels;

// Thống kê số lượt thi. Một lượt thi = một LanThi (sinh viên đã thực sự mở đề làm bài), tính vào kỳ
// chứa thời điểm bắt đầu. Kỳ (ngày / tuần / tháng / năm) tính giống thống kê lượt truy cập.
public class ThongKeLuotThiVM
{
    public KieuThongKeTruyCap Kieu { get; set; }
    public DateTime CapNhatLuc { get; set; }   // UTC

    // Bốn kỳ hiện tại, không phụ thuộc kiểu đang xem
    public SoLieuLuotThiVM HomNay { get; set; } = new();
    public SoLieuLuotThiVM TuanNay { get; set; } = new();
    public SoLieuLuotThiVM ThangNay { get; set; } = new();
    public SoLieuLuotThiVM NamNay { get; set; } = new();

    public int TongLuotThi { get; set; }
    public DateTime? GhiNhanTuLuc { get; set; }   // UTC; null khi chưa có lượt thi nào

    // Các mốc của kiểu đang xem, cũ trước mới sau
    public List<MocLuotThiVM> Mocs { get; set; } = new();
    public SoLieuLuotThiVM TrongKhoang { get; set; } = new();

    // Các lịch thi có lượt thi trong khoảng đang xem, nhiều lượt đứng trước
    public List<LichThiLuotThiVM> LichThis { get; set; } = new();
}

public class SoLieuLuotThiVM
{
    public int SoLuotThi { get; set; }
    public int SoSinhVien { get; set; }   // số sinh viên khác nhau

    // Chia theo trạng thái hiện tại của lượt thi; bốn số cộng lại bằng SoLuotThi
    public int SoDangLam { get; set; }
    public int SoDaNop { get; set; }
    public int SoHetGio { get; set; }
    public int SoDinhChi { get; set; }
}

public class MocLuotThiVM : SoLieuLuotThiVM
{
    public string Nhan { get; set; } = "";
    public string NhanPhu { get; set; } = "";
    public string NhanDayDu { get; set; } = "";
    public bool LaHienTai { get; set; }
}

public class LichThiLuotThiVM : SoLieuLuotThiVM
{
    public int LichThiId { get; set; }
    public string TenLichThi { get; set; } = "";
    public string TenMonHoc { get; set; } = "";
    public DateTime BatDauLichThi { get; set; }   // UTC
}
