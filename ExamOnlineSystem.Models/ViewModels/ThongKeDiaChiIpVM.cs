namespace ExamOnlineSystem.Models.ViewModels;

// Danh sách địa chỉ IP đã truy cập website, trong khoảng của kiểu đang xem (tính giống thống kê
// lượt truy cập) hoặc trong đúng một ngày
public class ThongKeDiaChiIpVM
{
    // Từ ngần này lượt mở trang trong cùng một phút / một giờ thì coi là bất thường
    public const int NguongPhutMacDinh = 30;
    public const int NguongGioMacDinh = 300;
    public const int SoIpNoiBat = 5;

    public KieuThongKeTruyCap Kieu { get; set; }
    public DateTime? Ngay { get; set; }        // khác null: đang xem riêng ngày này
    public DateTime CapNhatLuc { get; set; }   // UTC

    // Ngày đầu và ngày cuối của khoảng, giờ địa phương
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }

    // Mỗi IP một dòng, truy cập gần nhất đứng trước
    public List<DiaChiIpVM> DiaChis { get; set; } = new();
    public int TongLuot => DiaChis.Sum(d => d.SoLuot);

    public IEnumerable<DiaChiIpVM> NhieuNhat => DiaChis
        .OrderByDescending(d => d.SoLuot)
        .ThenByDescending(d => d.LanCuoi)
        .Take(SoIpNoiBat);

    public IEnumerable<DiaChiIpVM> GanNhat => DiaChis.Take(SoIpNoiBat);

    // Những ngày có lượt truy cập trong khoảng, mới nhất đứng trước
    public List<IpTheoNgayVM> TheoNgay { get; set; } = new();

    public int NguongPhut { get; set; } = NguongPhutMacDinh;
    public int NguongGio { get; set; } = NguongGioMacDinh;

    // Các IP chạm ngưỡng, vượt nhiều đứng trước
    public List<IpBatThuongVM> BatThuongs { get; set; } = new();
}

public class DiaChiIpVM
{
    public string DiaChi { get; set; } = "";   // rỗng khi máy chủ không xác định được IP
    public int SoLuot { get; set; }
    public int SoTrang { get; set; }           // số trang khác nhau đã mở

    // UTC; lần đầu và lần cuối trong khoảng đang xem
    public DateTime LanDau { get; set; }
    public DateTime LanCuoi { get; set; }

    // Của lần truy cập cuối
    public string TrangCuoi { get; set; } = "";
    public string ThietBi { get; set; } = "";
    public string TrinhDuyet { get; set; } = "";
    public string HeDieuHanh { get; set; } = "";
}

public class IpTheoNgayVM
{
    public DateTime Ngay { get; set; }         // giờ địa phương
    public int SoIp { get; set; }
    public int SoLuot { get; set; }
    public string IpNhieuNhat { get; set; } = "";
    public int SoLuotCuaIpNhieuNhat { get; set; }
}

public class IpBatThuongVM
{
    public string DiaChi { get; set; } = "";
    public int SoLuot { get; set; }            // cả khoảng đang xem

    // Số phút / giờ chạm ngưỡng; 0 là không chạm
    public int SoPhutVuot { get; set; }
    public int SoGioVuot { get; set; }

    // Phút và giờ nhiều lượt nhất (UTC); phút chỉ có khi chạm ngưỡng phút
    public int CaoNhatPhut { get; set; }
    public DateTime? PhutCaoNhat { get; set; }
    public int CaoNhatGio { get; set; }
    public DateTime GioCaoNhat { get; set; }
}
