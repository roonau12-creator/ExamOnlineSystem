namespace ExamOnlineSystem.Models.ViewModels;

// Một giám thị (đã được phân công hoặc có thể chọn để phân công)
public class GiamThiVM
{
    public string UserId { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool DangHoatDong { get; set; }
    public int? PhongThiId { get; set; }   // phòng được giao coi
    public string? MaPhong { get; set; }
}
