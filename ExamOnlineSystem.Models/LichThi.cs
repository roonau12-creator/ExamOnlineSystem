using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

// Lịch thi (ca thi): một đề thi đã phát hành, tổ chức trong khung giờ [ThoiGianBatDau, ThoiGianKetThuc]
// cho một hoặc nhiều lớp (LichThiLop). Thời gian làm bài = DeThi.ThoiLuong.
public class LichThi : CauHinhThi
{
    [Key]
    public int Id { get; set; }

    public string TenLichThi { get; set; } = string.Empty;

    public int DeThiId { get; set; }
    [ForeignKey(nameof(DeThiId))]
    public DeThi? DeThi { get; set; }

    // Khung giờ được vào thi (UTC)
    public DateTime ThoiGianBatDau { get; set; }
    public DateTime ThoiGianKetThuc { get; set; }

    // Giáo viên phụ trách / tạo lịch thi
    public int GiaoVienId { get; set; }
    [ForeignKey(nameof(GiaoVienId))]
    public GiaoVien? GiaoVien { get; set; }

    public string GhiChu { get; set; } = string.Empty;
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    // Xem TinhTrangLichThi. Giờ giấc (sắp / đang / đã diễn ra) chỉ tính cho lịch đã công bố
    public int TinhTrang { get; set; }

    // Xác nhận kết quả: khóa điểm và công bố cho sinh viên; null = chưa xác nhận
    public DateTime? NgayXacNhanKetQua { get; set; } // UTC
    [StringLength(200)]
    public string? NguoiXacNhan { get; set; }
    [StringLength(500)]
    public string? LyDoHuy { get; set; }

    // Ca thi trong danh mục khớp với khung giờ đã đặt (null = giờ tự nhập)
    public int? CaThiId { get; set; }
    [ForeignKey(nameof(CaThiId))]
    public CaThi? CaThi { get; set; }

    public List<PhongLichThi> PhongLichThis { get; set; } = new();

    public List<LichThiLop> LichThiLops { get; set; } = new();

    public LichThi()
    {
    }

    // Bản ghi mới mang theo quy tắc thi và mật khẩu của bản ghi nguồn
    public LichThi(LichThi nguonCauHinh) => ChepCauHinhTu(nguonCauHinh);

    // Ca thi thuộc một kỳ thi nhận quy tắc từ kỳ thi đó; null = lịch thi riêng lẻ
    public int? KyThiId { get; set; }
    [ForeignKey(nameof(KyThiId))]
    public KyThi? KyThi { get; set; }

    [StringLength(50)]
    public string? MatKhauThi { get; set; }           // mã phòng thi giám thị đọc cho thí sinh; null = không cần

    public void ChepCauHinhTu(LichThi nguon)
    {
        ChepQuyTacTu(nguon);
        MatKhauThi = nguon.MatKhauThi;
    }

    // Thời gian làm bài và tổng điểm áp dụng cho ca thi này
    public int ThoiLuongThi(DeThi de) => ThoiLuongRieng ?? de.ThoiLuong;
    public double TongDiemThi(DeThi de) => TongDiemRieng ?? de.TongDiem;
}

// Nháp: sinh viên chưa thấy. Đã hủy: sinh viên vẫn thấy kèm lý do nhưng không vào thi được
public static class TinhTrangLichThi
{
    public const int CongBo = 0;
    public const int Nhap = 1;
    public const int DaHuy = 2;
}

// Lớp tham gia lịch thi
public class LichThiLop
{
    [Key]
    public int Id { get; set; }

    public int LichThiId { get; set; }
    [ForeignKey(nameof(LichThiId))]
    public LichThi? LichThi { get; set; }

    public int LopId { get; set; }
    [ForeignKey(nameof(LopId))]
    public Lop? Lop { get; set; }
}
