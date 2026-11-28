using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models.ViewModels;

// Điều kiện lọc kết quả (nhận từ địa chỉ trang)
public class BoLocKetQua
{
    public const string Dat = "dat";
    public const string KhongDat = "khongdat";
    public const string ChuaCoDiem = "chuacodiem";

    public string? TuKhoa { get; set; }      // mã sinh viên hoặc họ tên
    public int? LopId { get; set; }
    public int? MonHocId { get; set; }
    public int? LichThiId { get; set; }
    public string? KetQua { get; set; }      // Dat / KhongDat / ChuaCoDiem

    [DataType(DataType.Date)]
    public DateTime? TuNgay { get; set; }    // ngày thi, giờ địa phương
    [DataType(DataType.Date)]
    public DateTime? DenNgay { get; set; }
}

// Số câu theo kết quả của một lượt thi. Đúng / sai / một phần chỉ tính câu chấm tự động đã trả lời
public class ThongKeCauVM
{
    public int Dung { get; set; }
    public int Sai { get; set; }
    public int MotPhan { get; set; }
    public int BoTrong { get; set; }
    public int TuLuan { get; set; }          // câu tự luận đã trả lời
    public int SoCau => Dung + Sai + MotPhan + BoTrong + TuLuan;
}

// Kết quả của một sinh viên ở một lịch thi (lấy theo lượt điểm cao nhất)
public class DongKetQuaVM
{
    public int SinhVienDuThiId { get; set; }
    public int LichThiId { get; set; }
    public string TenLichThi { get; set; } = string.Empty;
    public string TenMonHoc { get; set; } = string.Empty;
    public DateTime NgayThi { get; set; }    // UTC, giờ bắt đầu của lịch thi
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string MaLop { get; set; } = string.Empty;
    public int? SoBaoDanh { get; set; }
    public int TrangThai { get; set; }       // 0 chưa thi, 1 đang thi, 2 đã nộp
    public bool DaCongBo { get; set; }
    public double? Diem { get; set; }
    public double TongDiem { get; set; }
    public double DiemDat { get; set; }      // thang 10

    public int SoLuot { get; set; }
    public int? LanThiId { get; set; }       // lượt được lấy kết quả
    public TimeSpan? ThoiGianLam { get; set; }
    public ThongKeCauVM? ThongKe { get; set; } // null khi chưa có lượt nào đã nộp

    public double? DiemHe10 => QuyDoiDiem.He10(Diem, TongDiem);
    public string XepLoai => KetQuaLabel.XepLoai(DiemHe10);
    public string KetQua => KetQuaLabel.TenDat(DiemHe10, DiemDat);
}

public class TraCuuVM
{
    public const int SoDongToiDa = 500;      // trên trang; file xuất không giới hạn ở mức này

    public BoLocKetQua Loc { get; set; } = new();
    public List<DongKetQuaVM> Dong { get; set; } = new();
    public int TongSo { get; set; }
}

// Bài đã làm mà sinh viên được xem sau khi công bố. KHÔNG chứa đáp án đúng và lời giải
public class BaiCuaToiVM
{
    public int LanThiId { get; set; }
    public int LichThiId { get; set; }
    public int LanThu { get; set; }
    public int TrangThai { get; set; }
    public string TenLichThi { get; set; } = string.Empty;
    public string TenMonHoc { get; set; } = string.Empty;
    public DateTime ThoiGianBatDau { get; set; }   // UTC
    public DateTime? ThoiGianNopBai { get; set; }  // UTC
    public double? Diem { get; set; }
    public double TongDiem { get; set; }
    public double DiemDat { get; set; }
    public ThongKeCauVM ThongKe { get; set; } = new();
    public List<CauCuaToiVM> CauHois { get; set; } = new();

    public double? DiemHe10 => QuyDoiDiem.He10(Diem, TongDiem);
    public TimeSpan? ThoiGianLam => ThoiGianNopBai - ThoiGianBatDau;
}

public class CauCuaToiVM
{
    public int CauHoiLanThiId { get; set; }
    public int ThuTu { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public short LoaiCauHoi { get; set; }
    public decimal DiemToiDa { get; set; }
    public decimal Diem { get; set; }
    public string KetQua { get; set; } = string.Empty; // KetQuaCau
    public bool CoHinhAnh { get; set; }
    public string? NoiDungTraLoi { get; set; }
    public string? NhanXet { get; set; }
    public List<(string NoiDung, bool DaChon)> LuaChon { get; set; } = new();
}
