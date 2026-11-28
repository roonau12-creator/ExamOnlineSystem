namespace ExamOnlineSystem.Models.ViewModels;

// Một dòng trong bảng danh sách lịch thi
public class LichThiListItemVM
{
    public int Id { get; set; }
    public string TenLichThi { get; set; } = string.Empty;
    public int DeThiId { get; set; }
    public int? KyThiId { get; set; }
    public string MaDeThi { get; set; } = string.Empty;
    public string TenDeThi { get; set; } = string.Empty;
    public string TenMonHoc { get; set; } = string.Empty;
    public int ThoiLuong { get; set; }              // phút làm bài (theo đề)
    public DateTime ThoiGianBatDau { get; set; }    // UTC
    public DateTime ThoiGianKetThuc { get; set; }   // UTC
    public int GiaoVienId { get; set; }
    public string TenGiaoVien { get; set; } = string.Empty;
    public string GhiChu { get; set; } = string.Empty;
    public List<string> Lops { get; set; } = new(); // tên lớp tham gia
    public int SoSinhVien { get; set; }              // số thí sinh trong danh sách dự thi
    public int TinhTrang { get; set; }               // TinhTrangLichThi
    public List<string> Phongs { get; set; } = new(); // mã phòng
}

public static class TrangThaiLichThi
{
    public const string SapDienRa = "Sắp diễn ra";
    public const string DangDienRa = "Đang diễn ra";
    public const string DaKetThuc = "Đã kết thúc";
    public const string Nhap = "Nháp";
    public const string DaHuy = "Đã hủy";

    // Lịch nháp / đã hủy giữ nguyên trạng thái đó; lịch đã công bố tính theo thời gian hiện tại (UTC)
    public static string Tinh(DateTime batDau, DateTime ketThuc, DateTime bayGio, int tinhTrang) =>
        tinhTrang == TinhTrangLichThi.Nhap ? Nhap :
        tinhTrang == TinhTrangLichThi.DaHuy ? DaHuy :
        bayGio < batDau ? SapDienRa : bayGio <= ketThuc ? DangDienRa : DaKetThuc;

    // Màu Bootstrap của nhãn trạng thái
    public static string Mau(string trangThai) => trangThai switch
    {
        SapDienRa => "info",
        DangDienRa => "success",
        Nhap => "warning",
        DaHuy => "danger",
        _ => "secondary"
    };
}

// Form Tạo lịch thi (giờ nhập theo giờ địa phương của máy chủ, lưu UTC)
public class LichThiFormVM : CauHinhThiFormVM
{
    public int? KyThiId { get; set; } // ca thi thuộc kỳ thi nào (chỉ đặt khi tạo)

    // 0 = tạo mới; > 0 = đang sửa lịch thi này
    public int Id { get; set; }

    [System.ComponentModel.DataAnnotations.Display(Name = "Tên lịch thi")]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập tên lịch thi")]
    [System.ComponentModel.DataAnnotations.StringLength(200, ErrorMessage = "Tên lịch thi tối đa 200 ký tự")]
    public string TenLichThi { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Display(Name = "Đề thi (đã phát hành)")]
    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn đề thi")]
    public int DeThiId { get; set; }

    [System.ComponentModel.DataAnnotations.Display(Name = "Bắt đầu")]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng chọn thời gian bắt đầu")]
    public DateTime? ThoiGianBatDau { get; set; }

    [System.ComponentModel.DataAnnotations.Display(Name = "Kết thúc")]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng chọn thời gian kết thúc")]
    public DateTime? ThoiGianKetThuc { get; set; }

    public List<int> LopIds { get; set; } = new();

    public List<int> PhongIds { get; set; } = new();

    [System.ComponentModel.DataAnnotations.Display(Name = "Ca thi")]
    public int? CaThiId { get; set; }

    // Tạo mới: lưu ở dạng nháp, sinh viên chưa thấy
    public bool LuuNhap { get; set; }

    [System.ComponentModel.DataAnnotations.Display(Name = "Ghi chú")]
    [System.ComponentModel.DataAnnotations.DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? GhiChu { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Display(Name = "Mật khẩu vào thi")]
    [System.ComponentModel.DataAnnotations.StringLength(50, ErrorMessage = "Mật khẩu vào thi tối đa 50 ký tự")]
    public string? MatKhauThi { get; set; }
}

// Lớp để chọn vào lịch thi
public class LopChonVM
{
    public int Id { get; set; }
    public string MaLop { get; set; } = string.Empty;
    public string TenLop { get; set; } = string.Empty;
    public string TenKhoa { get; set; } = string.Empty;
    public int SoSinhVien { get; set; }
}

// Phòng để chọn vào lịch thi
public class PhongChonVM
{
    public int Id { get; set; }
    public string MaPhong { get; set; } = string.Empty;
    public string TenPhong { get; set; } = string.Empty;
    public string? DiaDiem { get; set; }
    public int SucChua { get; set; }
    public bool DangSuDung { get; set; }
}

// Trùng phòng, giám thị hoặc thí sinh với lịch thi khác
public record XungDotVM(bool LaPhong, string ThongBao);

// Lớp bị trùng giờ với một lịch thi khác
public class TrungLichVM
{
    public string TenLop { get; set; } = string.Empty;
    public string TenLichThi { get; set; } = string.Empty;
    public DateTime ThoiGianBatDau { get; set; }  // UTC
    public DateTime ThoiGianKetThuc { get; set; } // UTC
}
