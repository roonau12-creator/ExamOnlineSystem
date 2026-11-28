using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

// Danh mục phòng thi và ca thi
public interface IDanhMucThiService
{
    // Theo mã phòng
    Task<List<PhongChonVM>> GetPhongAsync();

    // Số lịch thi đang dùng từng phòng (phòng không có lịch thì không có trong kết quả)
    Task<Dictionary<int, int>> DemLichTheoPhongAsync();

    // Thêm (Id = 0) hoặc sửa. Trả về lý do nếu không lưu được
    Task<string?> LuuPhongAsync(PhongThi phong);

    Task<(bool Success, string Message)> XoaPhongAsync(int id);

    // Theo giờ bắt đầu
    Task<List<CaThi>> GetCaThiAsync();

    Task<string?> LuuCaThiAsync(CaThi ca);

    Task<(bool Success, string Message)> XoaCaThiAsync(int id);
}
