namespace ExamOnlineSystem.Models.ViewModels;

// Thời gian của từng lượt truy cập website, lọc theo ngày và địa chỉ IP, chia trang kết quả
public class ThongKeThoiGianTruyCapVM
{
    public DateTime CapNhatLuc { get; set; }   // UTC

    // Bộ lọc đang áp dụng; ngày theo giờ địa phương, tính cả hai đầu
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }
    public string? DiaChiIp { get; set; }      // null: mọi IP

    public int TongLuot { get; set; }          // số lượt khớp bộ lọc
    public int TrangHienTai { get; set; } = 1;
    public int TongSoTrang { get; set; } = 1;
    public int SoDongMoiTrang { get; set; }

    // Các lượt của trang kết quả hiện tại, mới nhất đứng trước
    public List<LuotTruyCapVM> Luots { get; set; } = new();
}

public class LuotTruyCapVM
{
    public DateTime ThoiDiem { get; set; }     // UTC
    public string DiaChiIp { get; set; } = ""; // rỗng khi máy chủ không xác định được IP
    public string DuongDan { get; set; } = "";
    public string ThietBi { get; set; } = "";
    public string TrinhDuyet { get; set; } = "";
    public string HeDieuHanh { get; set; } = "";
}
