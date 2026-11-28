using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

// Kỳ thi (vd: "Thi cuối kỳ CSDL"): một môn, quy tắc chung, gồm nhiều ca thi (LichThi) khác giờ, khác lớp
public class KyThi : CauHinhThi
{
    [Key]
    public int Id { get; set; }

    [StringLength(200)]
    public string TenKyThi { get; set; } = string.Empty;

    public int MonHocId { get; set; }
    [ForeignKey(nameof(MonHocId))]
    public MonHoc? MonHoc { get; set; }

    [StringLength(500)]
    public string? MoTa { get; set; }

    // Tài khoản tạo kỳ thi (được sửa); null nếu tài khoản đã bị xóa
    public string? NguoiTaoId { get; set; }
    [ForeignKey(nameof(NguoiTaoId))]
    public ApplicationUser? NguoiTao { get; set; }

    public DateTime NgayTao { get; set; } = DateTime.UtcNow; // UTC
}
