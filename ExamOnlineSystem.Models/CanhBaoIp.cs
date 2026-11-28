using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models;

public enum LoaiCanhBaoIp
{
    QuaNhieuRequest = 1,
    QuetDuongDan = 2,   // nhiều lỗi 404
    DoMatKhau = 3       // đăng nhập sai nhiều lần
}

// Một đợt truy cập bất thường của một IP: bắt đầu khi chạm ngưỡng, kéo dài đến khi
// IP ở dưới ngưỡng trọn một khoảng đếm
public class CanhBaoIp
{
    [Key]
    public int Id { get; set; }
    [MaxLength(64)]
    public string IpAddress { get; set; } = string.Empty;
    public LoaiCanhBaoIp Loai { get; set; }
    public DateTime BatDau { get; set; }    // UTC, lúc chạm ngưỡng
    public DateTime LanCuoi { get; set; }   // UTC, lần cuối còn ở mức chạm ngưỡng
    // Số lượng cao nhất đếm được trong một khoảng SoGiay
    public int CaoNhat { get; set; }
    public int SoGiay { get; set; }
}
