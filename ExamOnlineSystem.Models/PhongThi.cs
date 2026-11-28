using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

// Danh mục phòng thi
public class PhongThi
{
    [Key]
    public int Id { get; set; }

    [Display(Name = "Mã phòng")]
    [Required(ErrorMessage = "Vui lòng nhập mã phòng")]
    [StringLength(20, ErrorMessage = "Mã phòng tối đa 20 ký tự")]
    public string MaPhong { get; set; } = string.Empty;

    [Display(Name = "Tên phòng")]
    [Required(ErrorMessage = "Vui lòng nhập tên phòng")]
    [StringLength(100, ErrorMessage = "Tên phòng tối đa 100 ký tự")]
    public string TenPhong { get; set; } = string.Empty;

    [Display(Name = "Địa điểm")]
    [StringLength(200, ErrorMessage = "Địa điểm tối đa 200 ký tự")]
    public string? DiaDiem { get; set; }

    [Display(Name = "Sức chứa")]
    [Range(1, 1000, ErrorMessage = "Sức chứa từ 1 đến 1000")]
    public int SucChua { get; set; } = 40;

    // Ngừng dùng thì không chọn được cho lịch thi mới, lịch đã có vẫn giữ
    [Display(Name = "Đang sử dụng")]
    public bool DangSuDung { get; set; } = true;
}

// Phòng được dùng cho một lịch thi
public class PhongLichThi
{
    [Key]
    public int Id { get; set; }

    public int LichThiId { get; set; }
    [ForeignKey(nameof(LichThiId))]
    public LichThi? LichThi { get; set; }

    public int PhongThiId { get; set; }
    [ForeignKey(nameof(PhongThiId))]
    public PhongThi? PhongThi { get; set; }
}
