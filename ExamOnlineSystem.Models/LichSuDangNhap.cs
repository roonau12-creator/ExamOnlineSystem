using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

// Một lần đăng nhập thành công của một tài khoản
public class LichSuDangNhap
{
    [Key]
    public int Id { get; set; }
    public string ApplicationUserId { get; set; } = string.Empty;
    [ForeignKey(nameof(ApplicationUserId))]
    public ApplicationUser? ApplicationUser { get; set; }
    public DateTime ThoiGian { get; set; }   // UTC
    [MaxLength(64)]
    public string IpAddress { get; set; } = string.Empty;
    [MaxLength(512)]
    public string UserAgent { get; set; } = string.Empty;
}
