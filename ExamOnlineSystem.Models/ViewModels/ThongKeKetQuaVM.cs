using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models.ViewModels;

// ===== Thống kê kết quả thi (/Admin/ThongKe/KetQua) =====
// Quy ước:
//  - Chỉ tính lịch thi đã công bố (không tính nháp, đã hủy).
//  - "Bài thi" = một sinh viên ở một lịch thi, lấy điểm cao nhất trong các lượt; đạt / không đạt đếm theo bài thi.
//  - Số thí sinh đếm mỗi sinh viên một lần; lượt thi đếm mọi lần làm bài.
//  - Phạm vi điểm: mặc định chỉ lịch đã xác nhận kết quả; số thí sinh, lượt thi, kỳ thi không phụ thuộc phạm vi này.
public class BoLocThongKeKetQua
{
    public const string DaXacNhan = "xacnhan";
    public const string MoiDiem = "tatca";
    public const int KhongThuocKyThi = 0; // giá trị KyThiId để lọc lịch thi riêng lẻ

    public int? KhoaId { get; set; }        // khoa của sinh viên
    public int? MonHocId { get; set; }
    public int? KyThiId { get; set; }
    [DataType(DataType.Date)]
    public DateTime? TuNgay { get; set; }   // ngày bắt đầu lịch thi, giờ địa phương
    [DataType(DataType.Date)]
    public DateTime? DenNgay { get; set; }
    public string PhamVi { get; set; } = DaXacNhan;

    public bool TinhMoiDiem => PhamVi == MoiDiem;
}

public class SoLieuKetQuaVM
{
    public int SoThiSinh { get; set; }        // sinh viên có tên trong danh sách dự thi
    public int SoThiSinhDaThi { get; set; }
    public int SoLuotThi { get; set; }
    public int SoCaThi { get; set; }
    public int SoBaiCoDiem { get; set; }
    public int SoDat { get; set; }
    public double? DiemTrungBinh { get; set; } // thang 10

    public int SoKhongDat => SoBaiCoDiem - SoDat;
    public double? TiLeDat => SoBaiCoDiem == 0 ? null : Math.Round(SoDat * 100.0 / SoBaiCoDiem, 1);
}

// Một dòng thống kê theo khoa, môn học hoặc kỳ thi
public class NhomKetQuaVM : SoLieuKetQuaVM
{
    public string Ten { get; set; } = string.Empty;
}

public record MucChonVM(int Id, string Ten);

public class ThongKeKetQuaVM
{
    public BoLocThongKeKetQua Loc { get; set; } = new();
    public SoLieuKetQuaVM Tong { get; set; } = new();
    public int SoKyThi { get; set; }
    public int SoCaChuaXacNhan { get; set; }   // ca có điểm nhưng bị bỏ ra do chưa xác nhận

    public List<NhomKetQuaVM> TheoKhoa { get; set; } = new();
    public List<NhomKetQuaVM> TheoMon { get; set; } = new();
    public List<NhomKetQuaVM> TheoKyThi { get; set; } = new();

    // Danh sách cho ô lọc
    public List<MucChonVM> Khoas { get; set; } = new();
    public List<MucChonVM> MonHocs { get; set; } = new();
    public List<MucChonVM> KyThis { get; set; } = new();
}
