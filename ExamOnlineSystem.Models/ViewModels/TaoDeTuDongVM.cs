using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models.ViewModels;

public enum CachChiaDiem
{
    Deu = 1,        // mọi câu bằng điểm nhau
    TheoMucDo = 2,  // theo hệ số của mức độ khó
    TheoCauHoi = 3  // theo tỷ lệ điểm mặc định của câu hỏi
}

// Form Tạo đề tự động theo ma trận chủ đề × mức độ
public class TaoDeTuDongVM
{
    public const int SoDeToiDa = 20;
    public const int SoCauToiDa = 500;

    [Display(Name = "Mã đề thi")]
    [Required(ErrorMessage = "Vui lòng nhập mã đề thi")]
    [StringLength(50, ErrorMessage = "Mã đề thi tối đa 50 ký tự")]
    public string MaDeThi { get; set; } = string.Empty;

    [Display(Name = "Tên đề thi")]
    [Required(ErrorMessage = "Vui lòng nhập tên đề thi")]
    public string TenDeThi { get; set; } = string.Empty;

    [Display(Name = "Môn học")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn môn học")]
    public int MonHocId { get; set; }

    // Chỉ dùng khi người tạo không phải giảng viên
    [Display(Name = "Giảng viên")]
    public int? GiaoVienId { get; set; }

    [Display(Name = "Loại đề")]
    [Range(1, 3, ErrorMessage = "Vui lòng chọn loại đề")]
    public int LoaiDeThi { get; set; } = 1;

    [Display(Name = "Thời lượng (phút)")]
    [Range(1, 600, ErrorMessage = "Thời lượng phải từ 1 đến 600 phút")]
    public int ThoiLuong { get; set; } = 45;

    [Display(Name = "Tổng điểm")]
    [Range(0.25, 1000, ErrorMessage = "Tổng điểm phải lớn hơn 0")]
    public double TongDiem { get; set; } = 10;

    [Display(Name = "Số mã đề")]
    [Range(1, SoDeToiDa, ErrorMessage = "Số mã đề từ 1 đến 20")]
    public int SoDe { get; set; } = 1;

    [Display(Name = "Cách chia điểm")]
    [EnumDataType(typeof(CachChiaDiem), ErrorMessage = "Cách chia điểm không hợp lệ")]
    public CachChiaDiem CachChiaDiem { get; set; } = CachChiaDiem.Deu;

    [Display(Name = "Trộn thứ tự câu hỏi")]
    public bool TronCauHoi { get; set; } = true;

    [Display(Name = "Trộn thứ tự đáp án của câu trắc nghiệm")]
    public bool TronDapAn { get; set; } = true;

    // Các ô có số câu > 0 của ma trận
    public List<OMaTranVM> O { get; set; } = new();
}

public class OMaTranVM
{
    public int? DanhMucId { get; set; } // null = mọi chủ đề
    public int? MucDo { get; set; }     // null = mức bất kỳ
    public int SoCau { get; set; }
}
