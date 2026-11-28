namespace ExamOnlineSystem.Models.ViewModels;

// Một dòng trong danh sách lịch thi cần chấm
public class LichChamItemVM
{
    public int LichThiId { get; set; }
    public string TenLichThi { get; set; } = string.Empty;
    public string TenMonHoc { get; set; } = string.Empty;
    public DateTime ThoiGianKetThuc { get; set; } // UTC
    public int SoBaiDaNop { get; set; }
    public int SoBaiChoCham { get; set; }
    public int SoPhucKhaoCho { get; set; }
    public DateTime? NgayXacNhan { get; set; } // UTC
}

// Trang chấm bài của một lịch thi
public class LichChamVM : LichChamItemVM
{
    public bool DangThi { get; set; }          // còn trong giờ thi
    public int SoBaiDangLam { get; set; }
    public string? NguoiXacNhan { get; set; }
    public List<BaiChamItemVM> Bais { get; set; } = new();
    public List<PhucKhaoItemVM> PhucKhaos { get; set; } = new();

    // Điều kiện xác nhận kết quả; null = xác nhận được
    public string? LyDoChuaXacNhanDuoc =>
        DangThi ? "Lịch thi chưa kết thúc"
        : SoBaiDangLam > 0 ? $"Còn {SoBaiDangLam} bài đang làm"
        : SoBaiChoCham > 0 ? $"Còn {SoBaiChoCham} bài chưa chấm xong"
        : SoBaiDaNop == 0 ? "Chưa có bài nào được nộp"
        : null;
}

public class BaiChamItemVM
{
    public int LanThiId { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public int? SoBaoDanh { get; set; }
    public int LanThu { get; set; }
    public int TrangThai { get; set; }          // trạng thái lượt thi
    public DateTime? ThoiGianNopBai { get; set; } // UTC
    public int SoCauTuLuan { get; set; }        // câu tự luận có trả lời
    public int SoCauChuaCham { get; set; }
    public double? Diem { get; set; }
}

public class PhucKhaoItemVM
{
    public int Id { get; set; }
    public int LanThiId { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public int LanThu { get; set; }
    public string LyDo { get; set; } = string.Empty;
    public DateTime NgayGui { get; set; } // UTC
    public int TrangThai { get; set; }
    public string? PhanHoi { get; set; }
    public double? DiemTruoc { get; set; }
    public double? DiemSau { get; set; }
    public string? TenNguoiXuLy { get; set; }
    public string? TenNguoiTiepNhan { get; set; }
}

// Trang chấm một bài
public class BaiChamVM
{
    public BaiThiChiTietVM Bai { get; set; } = null!;
    public DateTime? NgayXacNhan { get; set; }   // UTC; khác null: điểm đã khóa
    public PhucKhao? PhucKhao { get; set; }      // yêu cầu của lượt này (nếu có)
    public List<LichSuDiem> LichSu { get; set; } = new();
    public int? BaiTiepTheoId { get; set; }      // bài còn chờ chấm kế tiếp của lịch thi

    // Sau khi xác nhận, điểm chỉ đổi qua quy trình phúc khảo
    public bool SuaDuoc => Bai.TrangThai != 0 && NgayXacNhan == null;
}

// Điểm và nhận xét nhập cho một câu
public class ChamCauVM
{
    public int CauHoiLanThiId { get; set; }
    public string? Diem { get; set; }   // nhập dạng chữ để nhận cả "1,5" và "1.5"; trống = chưa chấm / giữ nguyên
    public string? NhanXet { get; set; }
}

// Phúc khảo trên trang Chi tiết lịch thi của sinh viên
public class PhucKhaoCuaToiVM
{
    public int LanThiId { get; set; }
    public int LanThu { get; set; }
    public double? Diem { get; set; }
    public PhucKhaoSinhVienVM? YeuCau { get; set; }
}
