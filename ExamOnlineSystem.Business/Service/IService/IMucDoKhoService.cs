using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

public interface IMucDoKhoService
{
    // Mọi mức độ, từ dễ đến khó (đọc DB một lần trong mỗi request)
    Task<DanhSachMucDo> LayDanhSachAsync();

    Task<MucDoKho?> GetByIdAsync(int id);

    Task<bool> TenDaTonTaiAsync(string ten, int? boQuaId = null);

    // Id mức độ -> số câu hỏi đang dùng
    Task<Dictionary<int, int>> DemCauHoiAsync();

    Task CreateAsync(MucDoKho mucDo);

    Task<bool> UpdateAsync(MucDoKho mucDo);

    // Không xóa được mức đang có câu hỏi hoặc mức cuối cùng
    Task<(bool Success, string Message)> DeleteAsync(int id);
}
