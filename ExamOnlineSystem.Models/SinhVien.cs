using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

public class SinhVien
{
    [Key]
    public int Id { get; set; }
    // Id của IdentityUser là string (GUID) nên khóa ngoại cũng phải là string
    public string ApplicationUserId { get; set; } = string.Empty;
    [ForeignKey(nameof(ApplicationUserId))]
    public ApplicationUser? ApplicationUser { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    // DateOnly -> cột "date": chỉ lưu ngày
    public DateOnly NgaySinh { get; set; }
    public bool GioiTinh { get; set; }
    public int KhoaId { get; set; }
    [ForeignKey(nameof(KhoaId))]
    public Khoa? Khoa { get; set; }
    public int LopId { get; set; }
    [ForeignKey(nameof(LopId))]
    public Lop? Lop { get; set; }
    public string Email { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;

    // Sinh viên tự cập nhật trên cổng sinh viên
    [StringLength(300)]
    public string? DiaChi { get; set; }
    [StringLength(100)]
    public string? AnhDaiDien { get; set; } // tên file trong App_Data/AnhDaiDien; null = dùng chữ cái đầu
}