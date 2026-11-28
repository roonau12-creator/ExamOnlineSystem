using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

public interface IKyThiService
{
    // Mới nhất trước, kèm số ca thi và khoảng thời gian
    Task<List<KyThiListItemVM>> GetAllAsync();

    // Kèm môn học và người tạo; không theo dõi
    Task<KyThi?> GetByIdAsync(int id);

    Task<int> DemCaThiAsync(int kyThiId);

    Task CreateAsync(KyThi kyThi);

    // Lưu kỳ thi và chép quy tắc xuống các ca chưa diễn ra. Trả về số ca được cập nhật và số ca giữ nguyên
    Task<(int SoCaCapNhat, int SoCaGiuNguyen)> UpdateAsync(KyThi kyThi);

    // Chỉ xóa được kỳ thi không còn ca thi nào
    Task<(bool Success, string Message)> DeleteAsync(int id);
}
