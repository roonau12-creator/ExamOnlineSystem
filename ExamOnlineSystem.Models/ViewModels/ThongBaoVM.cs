namespace ExamOnlineSystem.Models.ViewModels;

// Một thông báo trên trang Thông báo / chuông thông báo
public class ThongBaoItemVM
{
    public int Id { get; set; }
    public int Loai { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? DuongDan { get; set; }
    public DateTime NgayTao { get; set; } // UTC
    public bool DaDoc { get; set; }
}

// Bộ lọc trang Thông báo (GET query)
public class BoLocThongBao
{
    public int? Loai { get; set; }
    public string? TuKhoa { get; set; }
    public bool ChuaDoc { get; set; }
    public int Trang { get; set; } = 1;
}

public class ThongBaoTrangVM
{
    public BoLocThongBao Loc { get; set; } = new();
    public List<ThongBaoItemVM> ThongBaos { get; set; } = new();
    public int TongSo { get; set; }       // theo bộ lọc
    public int SoChuaDoc { get; set; }    // tất cả, không theo bộ lọc
    public Dictionary<int, int> DemTheoLoai { get; set; } = new();
    public int KichThuocTrang { get; set; } = 15;
    public int SoTrang => Math.Max(1, (int)Math.Ceiling(TongSo / (double)KichThuocTrang));
}

// Dữ liệu cho chuông thông báo trên thanh trên cùng
public class ChuongThongBaoVM
{
    public int SoChuaDoc { get; set; }
    public List<ThongBaoItemVM> MoiNhat { get; set; } = new();
}
