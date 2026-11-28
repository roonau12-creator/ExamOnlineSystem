using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models.ViewModels;

// Phần cấu hình dùng chung cho form Kỳ thi và form Lịch thi (view _CauHinhThi)
public abstract class CauHinhThiFormVM
{
    [Display(Name = "Thời gian làm bài (phút)")]
    [Range(1, 600, ErrorMessage = "Thời gian làm bài từ 1 đến 600 phút")]
    public int? ThoiLuongRieng { get; set; }

    [Display(Name = "Số câu hỏi mỗi lượt thi")]
    [Range(1, 1000, ErrorMessage = "Số câu hỏi từ 1 đến 1000")]
    public int? SoCauRieng { get; set; }

    [Display(Name = "Tổng điểm")]
    [Range(0.25, 1000.0, ErrorMessage = "Tổng điểm từ 0,25 đến 1000")]
    public double? TongDiemRieng { get; set; }

    [Display(Name = "Điểm đạt (thang 10)")]
    [Range(0.0, 10.0, ErrorMessage = "Điểm đạt từ 0 đến 10")]
    public double DiemDat { get; set; } = 5;

    [Display(Name = "Số lượt được thi")]
    [Range(1, 10, ErrorMessage = "Số lượt thi từ 1 đến 10")]
    public int SoLanThiToiDa { get; set; } = 1;

    [Display(Name = "Câu nhiều đáp án: tính điểm từng phần")]
    public bool TinhDiemTungPhan { get; set; }

    [Display(Name = "Trộn thứ tự câu hỏi cho từng thí sinh")]
    public bool TronCauHoi { get; set; }

    [Display(Name = "Trộn thứ tự đáp án cho từng thí sinh")]
    public bool TronDapAn { get; set; }

    [Display(Name = "Kiểm tra việc mở / chuyển sang tab khác")]
    public bool KiemTraRoiTab { get; set; } = true;

    [Display(Name = "Số lần cảnh báo trước khi đình chỉ")]
    [Range(0, 10, ErrorMessage = "Số lần cảnh báo từ 0 đến 10")]
    public int SoLanCanhBaoRoiTab { get; set; }

    [Display(Name = "Chặn sao chép, dán, chuột phải")]
    public bool ChanSaoChep { get; set; }

    [Display(Name = "Yêu cầu làm bài toàn màn hình")]
    public bool YeuCauToanManHinh { get; set; }

    [Display(Name = "Giám sát qua webcam (chụp ảnh)")]
    public bool GiamSatWebcam { get; set; }

    [Display(Name = "Chụp ảnh mỗi (phút)")]
    [Range(1, 30, ErrorMessage = "Chu kỳ chụp ảnh từ 1 đến 30 phút")]
    public int PhutChupAnh { get; set; } = 3;

    [Display(Name = "Nội quy riêng của kỳ thi")]
    [StringLength(4000, ErrorMessage = "Nội quy tối đa 4000 ký tự")]
    public string? NoiQuy { get; set; }
}

// Form Tạo / Sửa kỳ thi
public class KyThiFormVM : CauHinhThiFormVM
{
    public int Id { get; set; }

    [Display(Name = "Tên kỳ thi")]
    [Required(ErrorMessage = "Vui lòng nhập tên kỳ thi")]
    [StringLength(200, ErrorMessage = "Tên kỳ thi tối đa 200 ký tự")]
    public string TenKyThi { get; set; } = string.Empty;

    [Display(Name = "Môn thi")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn môn thi")]
    public int MonHocId { get; set; }

    [Display(Name = "Mô tả")]
    [StringLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự")]
    public string? MoTa { get; set; }
}

// Một dòng trong danh sách kỳ thi
public class KyThiListItemVM
{
    public int Id { get; set; }
    public string TenKyThi { get; set; } = string.Empty;
    public string TenMonHoc { get; set; } = string.Empty;
    public string NguoiTao { get; set; } = string.Empty;
    public int SoCaThi { get; set; }
    public DateTime? CaDauTien { get; set; } // UTC
    public DateTime? CaCuoiCung { get; set; } // UTC, giờ kết thúc
}
