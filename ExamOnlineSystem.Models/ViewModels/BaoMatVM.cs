namespace ExamOnlineSystem.Models.ViewModels;

// Các khoảng thời gian chọn được trên trang bảo mật (tính theo giờ, lùi từ hiện tại)
public static class KhoangBaoMat
{
    public static readonly (int SoGio, string Ten)[] TatCa =
    {
        (24, "24 giờ"),
        (24 * 7, "7 ngày"),
        (24 * 30, "30 ngày")
    };

    public static int ChuanHoa(int soGio) => TatCa.Any(k => k.SoGio == soGio) ? soGio : TatCa[0].SoGio;

    public static string Ten(int soGio) => TatCa.First(k => k.SoGio == soGio).Ten;
}

public static class LoaiCanhBaoLabel
{
    public static string Ten(LoaiCanhBaoIp loai) => loai switch
    {
        LoaiCanhBaoIp.QuaNhieuRequest => "Gửi quá nhiều request",
        LoaiCanhBaoIp.QuetDuongDan => "Quét đường dẫn (nhiều lỗi 404)",
        LoaiCanhBaoIp.DoMatKhau => "Đăng nhập sai nhiều lần",
        _ => "—"
    };

    // Danh từ đứng sau con số
    public static string DonVi(LoaiCanhBaoIp loai) => loai switch
    {
        LoaiCanhBaoIp.QuetDuongDan => "lỗi 404",
        LoaiCanhBaoIp.DoMatKhau => "lần sai",
        _ => "request"
    };

    public static string KhoangDem(int soGiay) =>
        soGiay % 60 == 0 ? $"{soGiay / 60} phút" : $"{soGiay} giây";

    public static string LyDo(LyDoDangNhapThatBai lyDo) => lyDo switch
    {
        LyDoDangNhapThatBai.EmailKhongTonTai => "Email không tồn tại",
        LyDoDangNhapThatBai.SaiMatKhau => "Sai mật khẩu",
        LyDoDangNhapThatBai.TaiKhoanBiVoHieu => "Tài khoản bị vô hiệu hóa",
        LyDoDangNhapThatBai.TaiKhoanTamKhoa => "Tài khoản đang tạm khóa",
        LyDoDangNhapThatBai.ChuaDuocPhep => "Chưa được phép đăng nhập",
        _ => "—"
    };
}

public class CanhBaoTrangVM
{
    public int SoGio { get; set; }
    public DateTime CapNhatLuc { get; set; }   // UTC
    public List<NguongCanhBaoVM> Nguongs { get; set; } = new();
    public List<CanhBaoDongVM> CanhBaos { get; set; } = new();   // mới nhất đứng trước
}

public class NguongCanhBaoVM
{
    public LoaiCanhBaoIp Loai { get; set; }
    public int SoLuong { get; set; }
    public int SoGiay { get; set; }
    public int SoIp { get; set; }   // số IP bị cảnh báo loại này trong khoảng đang xem
}

public class CanhBaoDongVM
{
    public string DiaChi { get; set; } = "";
    public LoaiCanhBaoIp Loai { get; set; }
    public DateTime BatDau { get; set; }    // UTC
    public DateTime LanCuoi { get; set; }   // UTC
    public int CaoNhat { get; set; }
    public int SoGiay { get; set; }
    public bool DangDienRa { get; set; }
    public bool DaChan { get; set; }
}

public class DangNhapThatBaiTrangVM
{
    public const int SoLanToiThieuMacDinh = 5;
    public const int SoDongToiDa = 1000;

    public int SoGio { get; set; }
    public string? DiaChiIp { get; set; }   // khác null: chỉ xem IP này
    public int SoLanToiThieu { get; set; }
    public DateTime CapNhatLuc { get; set; }   // UTC
    public int TongLan { get; set; }
    public int SoIp { get; set; }
    public int SoEmail { get; set; }

    // IP thất bại từ SoLanToiThieu lần trở lên, nhiều lần đứng trước
    public List<IpThuDangNhapVM> IpNhieuLan { get; set; } = new();

    // Tối đa SoDongToiDa lần mới nhất
    public List<DangNhapThatBai> Luots { get; set; } = new();
}

public class IpThuDangNhapVM
{
    public string DiaChi { get; set; } = "";
    public int SoLan { get; set; }
    public int SoEmail { get; set; }        // số email khác nhau đã thử
    public DateTime LanDau { get; set; }    // UTC
    public DateTime LanCuoi { get; set; }   // UTC
    public bool DaChan { get; set; }
}

public class IpBiChanTrangVM
{
    // Thời hạn chặn chọn được, tính theo giờ; 0 là đến khi gỡ
    public static readonly (int SoGio, string Ten)[] ThoiHan =
    {
        (1, "1 giờ"),
        (24, "24 giờ"),
        (24 * 7, "7 ngày"),
        (0, "Đến khi gỡ chặn")
    };

    public string? DiaChiIp { get; set; }   // điền sẵn vào form chặn
    public string IpCuaBan { get; set; } = "";
    public DateTime CapNhatLuc { get; set; }   // UTC
    public List<IpBiChan> DanhSach { get; set; } = new();   // mới chặn đứng trước
}
