using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models;

// Danh mục ca thi: khung giờ trong ngày để điền nhanh giờ bắt đầu / kết thúc khi lập lịch
public class CaThi
{
    [Key]
    public int Id { get; set; }

    [Display(Name = "Tên ca")]
    [Required(ErrorMessage = "Vui lòng nhập tên ca")]
    [StringLength(50, ErrorMessage = "Tên ca tối đa 50 ký tự")]
    public string TenCa { get; set; } = string.Empty;

    [Display(Name = "Giờ bắt đầu")]
    public TimeOnly GioBatDau { get; set; }

    [Display(Name = "Giờ kết thúc")]
    public TimeOnly GioKetThuc { get; set; }

    // Khung giờ địa phương [batDau, ketThuc] có đúng bằng ca này không
    public bool Khop(DateTime batDau, DateTime ketThuc) =>
        batDau.Date == ketThuc.Date &&
        TimeOnly.FromDateTime(batDau) == GioBatDau && TimeOnly.FromDateTime(ketThuc) == GioKetThuc;
}
