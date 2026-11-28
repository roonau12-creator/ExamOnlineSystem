using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

// Phân công tài khoản coi thi một lịch thi. Người không có quyền "xem mọi lịch thi" chỉ thấy lịch được phân công
public class GiamThiLichThi
{
    [Key]
    public int Id { get; set; }

    public int LichThiId { get; set; }
    [ForeignKey(nameof(LichThiId))]
    public LichThi? LichThi { get; set; }

    public string ApplicationUserId { get; set; } = string.Empty;
    [ForeignKey(nameof(ApplicationUserId))]
    public ApplicationUser? ApplicationUser { get; set; }

    public DateTime NgayPhanCong { get; set; } = DateTime.UtcNow; // UTC

    // Phòng được giao coi; null = chưa gắn phòng cụ thể
    public int? PhongThiId { get; set; }
    [ForeignKey(nameof(PhongThiId))]
    public PhongThi? PhongThi { get; set; }
}
