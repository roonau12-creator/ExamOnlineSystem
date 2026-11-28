namespace ExamOnlineSystem.Models.ViewModels;

// ===== Trang làm bài gửi tín hiệu =====
public class TinHieuGuiLenVM
{
    public string ThietBi { get; set; } = string.Empty;   // mã ngẫu nhiên trình duyệt tự sinh và giữ
    public int Camera { get; set; }                       // TrangThaiCamera
    public List<int> DaXem { get; set; } = new();         // lời nhắc của giám thị đã xem
}

public class TinHieuVM
{
    public bool Success { get; set; }
    public int TrangThai { get; set; }       // LanThi.TrangThai; khác 0 = bài đã đóng, trang làm bài phải khóa
    public int ConLaiGiay { get; set; }
    public int PhutBuThem { get; set; }
    public string? LyDoDinhChi { get; set; }
    public List<ThongBaoThiVM> ThongBao { get; set; } = new();
}

// Lời nhắc / thông báo của giám thị gửi cho thí sinh
public class ThongBaoThiVM
{
    public int Id { get; set; }
    public bool LaCanhBao { get; set; }
    public string NoiDung { get; set; } = string.Empty;
}

// ===== Danh sách lịch thi cần giám sát =====
public class LichGiamSatVM
{
    public int LichThiId { get; set; }
    public string TenLichThi { get; set; } = string.Empty;
    public string TenMonHoc { get; set; } = string.Empty;
    public DateTime ThoiGianBatDau { get; set; }    // UTC
    public DateTime ThoiGianKetThuc { get; set; }   // UTC
    public int SoThiSinh { get; set; }
    public int SoDangLam { get; set; }
    public int SoMatKetNoi { get; set; }
    public int SoBatThuong { get; set; }
}

// ===== Trang theo dõi một lịch thi (trả về dạng JSON, tự làm mới) =====
public class TheoDoiThiVM
{
    public List<ThiSinhTheoDoiVM> ThiSinhs { get; set; } = new();
    public List<SuKienTheoDoiVM> SuKiens { get; set; } = new();   // sự kiện bất thường mới nhất trước
}

public static class MaTrangThaiThi
{
    public const string ChuaVao = "chua-vao";
    public const string DangLam = "dang-lam";
    public const string MatKetNoi = "mat-ket-noi";
    public const string DaNop = "da-nop";
    public const string HetGio = "het-gio";
    public const string DinhChi = "dinh-chi";
}

public class ThiSinhTheoDoiVM
{
    public int SinhVienDuThiId { get; set; }
    public int? LanThiId { get; set; }      // lượt đang làm, không có thì lượt mới nhất
    public int LanThu { get; set; }
    public int? SoBaoDanh { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public int? PhongThiId { get; set; }
    public string? MaPhong { get; set; }

    public string TrangThai { get; set; } = MaTrangThaiThi.ChuaVao;
    public int SoCau { get; set; }
    public int SoDaLam { get; set; }
    public int? ConLaiGiay { get; set; }
    public int PhutBuThem { get; set; }
    public int SoRoiTab { get; set; }
    public int SoBatThuong { get; set; }
    public string? LyDoDinhChi { get; set; }
    public DateTime? BatDau { get; set; }
    public DateTime? NopBai { get; set; }

    // Chỉ gửi cho người được thao tác trên thí sinh này
    public DateTime? DangNhapLuc { get; set; }
    public int? TinHieuCachGiay { get; set; }   // tín hiệu cuối cách đây bao lâu
    public string? Ip { get; set; }
    public string? TrinhDuyet { get; set; }
    public int Camera { get; set; }
    public int? AnhId { get; set; }

    public bool DuocThaoTac { get; set; }
    public int PhutDaKhoa { get; set; }         // bài bị đình chỉ: số phút đã bị khóa
}

public class SuKienTheoDoiVM
{
    public int Id { get; set; }
    public int SinhVienDuThiId { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public int? PhongThiId { get; set; }
    public DateTime ThoiGian { get; set; }
    public string Loai { get; set; } = string.Empty;
    public string MoTa { get; set; } = string.Empty;
}

// ===== Trang nhật ký của một thí sinh =====
public class ThiSinhGiamSatVM
{
    public int LichThiId { get; set; }
    public string TenLichThi { get; set; } = string.Empty;
    public bool DaXacNhanKetQua { get; set; }
    public bool CoCamera { get; set; }

    public int SinhVienDuThiId { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public int? SoBaoDanh { get; set; }
    public int? PhongThiId { get; set; }
    public string? MaPhong { get; set; }

    public List<LanThi> CacLuot { get; set; } = new();
    public LanThi? Luot { get; set; }                 // lượt đang xem
    public string TrangThai { get; set; } = MaTrangThaiThi.ChuaVao;
    public int? ConLaiGiay { get; set; }
    public int SoCau { get; set; }
    public int SoDaLam { get; set; }
    public int PhutDaKhoa { get; set; }
    public bool ChoThiTiepDuoc { get; set; }

    public List<NhatKyThi> NhatKy { get; set; } = new();
    public List<AnhGiamSat> Anhs { get; set; } = new();
    public List<LichSuDangNhap> DangNhaps { get; set; } = new();
}
