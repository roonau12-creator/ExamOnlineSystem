using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models;

// Mức độ khó của câu hỏi (CauHoi.MucDo trỏ tới Id). Quản lý tại /Admin/MucDoKho
public class MucDoKho
{
    [Key]
    public int Id { get; set; }

    // Không cho dấu phẩy, nháy kép vì tên được ghi vào danh sách chọn của file Excel mẫu
    [Display(Name = "Tên mức độ")]
    [Required(ErrorMessage = "Vui lòng nhập tên mức độ")]
    [StringLength(50, ErrorMessage = "Tên mức độ tối đa 50 ký tự")]
    [RegularExpression("^[^,\"]+$", ErrorMessage = "Tên mức độ không được chứa dấu phẩy hoặc dấu nháy kép")]
    public string TenMucDo { get; set; } = string.Empty;

    // Tên màu Bootstrap của nhãn (xem MauSacCo)
    [Display(Name = "Màu nhãn")]
    [Required(ErrorMessage = "Vui lòng chọn màu")]
    [StringLength(20)]
    public string MauSac { get; set; } = "secondary";

    // Số nhỏ = dễ hơn
    [Display(Name = "Thứ tự (nhỏ = dễ hơn)")]
    [Range(1, 1000, ErrorMessage = "Thứ tự từ 1 đến 1000")]
    public int ThuTu { get; set; } = 1;

    // Hệ số mặc định khi phân bổ điểm đề thi theo mức độ
    [Display(Name = "Hệ số điểm")]
    [Range(0.1, 100, ErrorMessage = "Hệ số điểm từ 0,1 đến 100")]
    public double HeSoDiem { get; set; } = 1;

    [Display(Name = "Mô tả")]
    [StringLength(200, ErrorMessage = "Mô tả tối đa 200 ký tự")]
    public string? MoTa { get; set; }

    public static readonly IReadOnlyDictionary<string, string> MauSacCo = new Dictionary<string, string>
    {
        ["success"] = "Xanh lá",
        ["info"] = "Xanh da trời",
        ["primary"] = "Xanh dương",
        ["warning"] = "Vàng",
        ["danger"] = "Đỏ",
        ["secondary"] = "Xám",
        ["dark"] = "Đen"
    };
}
