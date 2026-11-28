using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

// Thông báo gửi tới một tài khoản (hiện ở chuông thông báo và trang Thông báo của cổng sinh viên)
public class ThongBao
{
    [Key]
    public int Id { get; set; }

    public string ApplicationUserId { get; set; } = string.Empty;
    [ForeignKey(nameof(ApplicationUserId))]
    public ApplicationUser? ApplicationUser { get; set; }

    public int Loai { get; set; } // xem LoaiThongBao

    [StringLength(200)]
    public string TieuDe { get; set; } = string.Empty;

    [StringLength(1000)]
    public string NoiDung { get; set; } = string.Empty;

    // Đường dẫn trong hệ thống (bắt đầu bằng "/"); null = không có trang liên quan
    [StringLength(500)]
    public string? DuongDan { get; set; }

    public DateTime NgayTao { get; set; } = DateTime.UtcNow; // UTC
    public DateTime? NgayDoc { get; set; }                   // UTC; null = chưa đọc

    // Người dùng xóa thì chỉ ẩn đi, để thông báo tự sinh không bị tạo lại
    public bool DaXoa { get; set; }

    // Khóa chống trùng cho thông báo tự sinh, vd "nhac:15" (mỗi tài khoản một lần); null = không kiểm tra
    [StringLength(100)]
    public string? Khoa { get; set; }

    [NotMapped]
    public bool DaDoc => NgayDoc != null;
}

public static class LoaiThongBao
{
    public const int LichThi = 1;     // được xếp lịch thi, lịch thi bị hủy
    public const int NhacLich = 2;    // sắp đến giờ thi
    public const int KetQua = 3;      // kết quả được công bố
    public const int PhucKhao = 4;    // tiến trình phúc khảo
    public const int HeThong = 5;     // thông báo chung

    public static readonly int[] TatCa = { LichThi, NhacLich, KetQua, PhucKhao, HeThong };

    public static string Ten(int loai) => loai switch
    {
        LichThi => "Lịch thi",
        NhacLich => "Nhắc lịch thi",
        KetQua => "Kết quả thi",
        PhucKhao => "Phúc khảo",
        _ => "Thông báo hệ thống"
    };

    public static string Icon(int loai) => loai switch
    {
        LichThi => "bi-calendar-event",
        NhacLich => "bi-alarm",
        KetQua => "bi-award",
        PhucKhao => "bi-chat-square-text",
        _ => "bi-megaphone"
    };

    // Lớp màu trong student.css (sp-tone-*)
    public static string Tone(int loai) => loai switch
    {
        LichThi => "blue",
        NhacLich => "orange",
        KetQua => "green",
        PhucKhao => "violet",
        _ => "gray"
    };
}
