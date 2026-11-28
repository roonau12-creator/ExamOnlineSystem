namespace ExamOnlineSystem.Models.ViewModels;

// Trang "Hồ sơ cá nhân" chung của mọi tài khoản (/Identity/Account/Profile)
public class HoSoCaNhanVM
{
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? ChucDanh { get; set; }
    public string? TenKhoa { get; set; }
    public DateTime NgayTao { get; set; }          // UTC
    public DateTime? LanDangNhapCuoi { get; set; } // UTC

    // Hồ sơ nghiệp vụ gắn với tài khoản (nếu có)
    public string? MaGiaoVien { get; set; }
    public string? TenBoMon { get; set; }
    public string? MaSinhVien { get; set; }

    // Thông tin được tự sửa
    public CapNhatLienHeVM LienHe { get; set; } = new();
}
