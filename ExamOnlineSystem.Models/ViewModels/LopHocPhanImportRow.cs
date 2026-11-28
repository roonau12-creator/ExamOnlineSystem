namespace ExamOnlineSystem.Models.ViewModels;

// Một lớp học phần đọc từ file Excel (đã kiểm tra hợp lệ).
// SiSoToiDa / GhiChu = null (ô để trống): lớp mới dùng giá trị mặc định, lớp đã có giữ nguyên giá trị cũ.
public record LopHocPhanImportRow(
    string MaLopHocPhan,
    string TenLopHocPhan,
    int HocPhanId,
    int NamHocId,
    int HocKy,
    int? SiSoToiDa,
    string? GhiChu);
