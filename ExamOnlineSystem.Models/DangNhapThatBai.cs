using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models;

public enum LyDoDangNhapThatBai
{
    EmailKhongTonTai = 1,
    SaiMatKhau = 2,
    TaiKhoanBiVoHieu = 3,
    TaiKhoanTamKhoa = 4,
    ChuaDuocPhep = 5
}

// Một lần đăng nhập thất bại. Không bao giờ lưu mật khẩu đã nhập.
public class DangNhapThatBai
{
    [Key]
    public int Id { get; set; }
    public DateTime ThoiGian { get; set; }   // UTC
    [MaxLength(64)]
    public string IpAddress { get; set; } = string.Empty;
    // Email người dùng gõ vào, có thể không ứng với tài khoản nào
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;
    public LyDoDangNhapThatBai LyDo { get; set; }
    [MaxLength(512)]
    public string UserAgent { get; set; } = string.Empty;
}
