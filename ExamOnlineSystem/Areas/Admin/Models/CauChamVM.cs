using System.Globalization;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Areas.Admin.Models;

// Một thẻ câu hỏi trên trang chấm bài và trang xử lý phúc khảo (_CauCham.cshtml)
public record CauChamVM(CauHoiBaiLamVM Cau, int ViTri, bool Sua, string Diem, string? NhanXet)
{
    // nhap: giá trị người chấm đã gõ (khi hiện lại form hoặc từ đề xuất); null = lấy giá trị đang lưu
    public static CauChamVM Tao(CauHoiBaiLamVM cau, int viTri, bool sua, ChamCauVM? nhap) => new(cau, viTri, sua,
        nhap != null ? nhap.Diem ?? "" : cau.DiemCham?.ToString("0.##", CultureInfo.InvariantCulture) ?? "",
        nhap != null ? nhap.NhanXet : cau.NhanXet);
}
