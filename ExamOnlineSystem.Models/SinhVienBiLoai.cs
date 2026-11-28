using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

// Sinh viên thuộc lớp tham gia nhưng bị loại khỏi danh sách dự thi (không đủ điều kiện...).
// Có dòng ở đây thì không được đồng bộ lại vào SinhVienDuThi
public class SinhVienBiLoai
{
    [Key]
    public int Id { get; set; }

    public int LichThiId { get; set; }
    [ForeignKey(nameof(LichThiId))]
    public LichThi? LichThi { get; set; }

    public int SinhVienId { get; set; }
    [ForeignKey(nameof(SinhVienId))]
    public SinhVien? SinhVien { get; set; }

    [StringLength(500)]
    public string LyDo { get; set; } = string.Empty;

    public DateTime NgayLoai { get; set; } = DateTime.UtcNow; // UTC
}
