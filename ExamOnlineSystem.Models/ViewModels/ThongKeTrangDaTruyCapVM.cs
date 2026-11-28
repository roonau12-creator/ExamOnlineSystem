namespace ExamOnlineSystem.Models.ViewModels;

// Danh sách trang đã được truy cập, của cả website hoặc của một địa chỉ IP.
// Khoảng thời gian tính giống thống kê lượt truy cập.
public class ThongKeTrangDaTruyCapVM
{
    public KieuThongKeTruyCap Kieu { get; set; }
    public DateTime? Ngay { get; set; }        // khác null: đang xem riêng ngày này
    // null: mọi khách; rỗng: các lượt máy chủ không xác định được IP
    public string? DiaChiIp { get; set; }
    public DateTime CapNhatLuc { get; set; }   // UTC
    public DateTime TuNgay { get; set; }       // ngày đầu của khoảng, giờ địa phương

    // Mỗi trang một dòng, truy cập gần nhất đứng trước
    public List<TrangDaTruyCapVM> Trangs { get; set; } = new();
    public int TongLuot => Trangs.Sum(t => t.SoLuot);
}

public class TrangDaTruyCapVM : TrangTruyCapVM
{
    // UTC; lần đầu và lần cuối trong khoảng đang xem
    public DateTime LanDau { get; set; }
    public DateTime LanCuoi { get; set; }
}
