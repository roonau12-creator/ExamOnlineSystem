using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

// Lần thi của một sinh viên dự thi (lưu từng lượt làm bài: thời gian, trạng thái và điểm)
public class LanThi
{
    [Key]
    public int Id { get; set; }

    public int SinhVienDuThiId { get; set; }
    [ForeignKey(nameof(SinhVienDuThiId))]
    public SinhVienDuThi? SinhVienDuThi { get; set; }

    public int LanThu { get; set; } = 1;

    // Thời điểm bắt đầu và nộp bài của lần thi (UTC)
    public DateTime ThoiGianBatDau { get; set; } = DateTime.UtcNow;
    public DateTime? ThoiGianNopBai { get; set; }

    // 0: Đang làm bài, 1: Đã nộp bài, 2: Hết giờ, 3: Đình chỉ (rời tab quá số lần, hoặc giám thị đình chỉ)
    public int TrangThai { get; set; }

    public double? Diem { get; set; }

    public int SoLanRoiTab { get; set; } // số lần rời trang làm bài đã ghi nhận

    // ===== Giám sát =====
    public int PhutBuThem { get; set; }               // giám thị cộng thêm giờ làm bài
    public DateTime? LanCuoiTinHieu { get; set; }     // tín hiệu mới nhất từ trang làm bài (UTC)
    public bool MatKetNoi { get; set; }               // đã ghi nhận mất kết nối, chờ tín hiệu trở lại
    [StringLength(64)]
    public string? IpGanNhat { get; set; }
    [StringLength(64)]
    public string? MaThietBi { get; set; }
    [StringLength(200)]
    public string? TrinhDuyet { get; set; }
    public int TrangThaiCamera { get; set; }          // xem lớp TrangThaiCamera
    [StringLength(500)]
    public string? LyDoDinhChi { get; set; }
}
