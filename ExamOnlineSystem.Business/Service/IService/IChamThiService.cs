using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

// Chấm bài, sửa điểm, xác nhận kết quả, phúc khảo và phân công giám khảo.
// Quyền theo lịch thi do nơi gọi kiểm tra (xem Services/QuyenChamThi.cs).
public interface IChamThiService
{
    // Id lịch thi tài khoản được chấm: mình phụ trách (giảng viên) hoặc được phân công giám khảo
    Task<HashSet<int>> GetLichDuocChamAsync(string userId);

    Task<bool> LaGiangVienPhuTrachAsync(int lichThiId, string userId);

    // Lịch thi và tên file ảnh của một câu trong lượt thi
    Task<(int? LichThiId, string? TenFile)> GetHinhAnhAsync(int cauHoiLanThiId);

    // Lịch thi đã có bài nộp; chiLich = null: tất cả
    Task<List<LichChamItemVM>> GetDanhSachAsync(HashSet<int>? chiLich);

    Task<LichChamVM?> GetLichAsync(int lichThiId);

    // Trang chấm một bài; null nếu không có lượt thi
    Task<BaiChamVM?> GetBaiAsync(int lanThiId);

    // Id lịch thi của một lượt thi
    Task<int?> GetLichThiIdAsync(int lanThiId);

    // Lưu điểm khi chưa xác nhận kết quả. Câu để trống điểm giữ nguyên.
    // Đổi điểm đã có thì phải có lý do
    Task<(bool Success, string Message)> LuuDiemAsync(int lanThiId, IReadOnlyList<ChamCauVM> cacCau, string? lyDo,
        string nguoiChamId, string tenNguoiCham);

    // ----- Quy trình phúc khảo. Quyền theo lịch thi do nơi gọi kiểm tra; người đề xuất không tự duyệt được -----

    // Mọi đơn của các lịch thi trong phạm vi (null = tất cả), cũ trước
    Task<List<DonPhucKhaoItemVM>> GetDonPhucKhaoAsync(HashSet<int>? chiLich);

    Task<int?> GetLichThiCuaDonAsync(int phucKhaoId);

    // Đơn kèm bài thi, đề xuất và nhật ký xử lý
    Task<ChiTietPhucKhaoVM?> GetDonAsync(int phucKhaoId);

    Task<(bool Success, string Message)> TiepNhanAsync(int phucKhaoId, string userId, string ten);

    // Người đã nhận trả đơn, hoặc người duyệt thu hồi, để người khác nhận
    Task<(bool Success, string Message)> TraDonAsync(int phucKhaoId, string userId, string ten, bool laNguoiDuyet,
        string? ghiChu);

    // Người đã nhận đề xuất điều chỉnh (chapNhan, phải đổi ít nhất một điểm) hoặc giữ nguyên; điểm chưa đổi
    Task<(bool Success, string Message)> DeXuatAsync(int phucKhaoId, string userId, string ten, bool chapNhan,
        IReadOnlyList<ChamCauVM> cacCau, string? phanHoi);

    // Áp đề xuất và công bố kết quả phúc khảo
    Task<(bool Success, string Message)> PheDuyetAsync(int phucKhaoId, string userId, string ten);

    Task<(bool Success, string Message)> TraLaiAsync(int phucKhaoId, string userId, string ten, string? ghiChu);

    // Trang "Phúc khảo của tôi": các đơn đã gửi và lượt thi còn trong hạn gửi
    Task<PhucKhaoCuaToiTrangVM> GetPhucKhaoCuaToiAsync(int sinhVienId);

    // Khóa điểm và công bố cho sinh viên
    Task<(bool Success, string Message)> XacNhanAsync(int lichThiId, string tenNguoiXacNhan);

    // Mở khóa để sửa; sinh viên không còn thấy điểm cho tới khi xác nhận lại
    Task<(bool Success, string Message)> HuyXacNhanAsync(int lichThiId);

    // Sinh viên gửi phúc khảo cho lượt thi của chính mình
    Task<(bool Success, string Message)> GuiPhucKhaoAsync(int sinhVienId, int lanThiId, string? lyDo);

    // Các lượt đã nộp của sinh viên ở lịch thi kèm yêu cầu phúc khảo; chỉ có dữ liệu khi đã xác nhận kết quả
    Task<(DateTime? NgayXacNhan, List<PhucKhaoCuaToiVM> Luots)> GetPhucKhaoCuaSinhVienAsync(int sinhVienId, int lichThiId);

    Task<List<GiamThiVM>> GetGiamKhaoAsync(int lichThiId);

    // Tài khoản đang hoạt động mang vai trò Giám khảo
    Task<List<GiamThiVM>> GetUngVienGiamKhaoAsync();

    // Thay danh sách giám khảo; người mới thêm phải là ứng viên hợp lệ, nếu không trả về false
    Task<bool> LuuGiamKhaoAsync(int lichThiId, IEnumerable<string> userIds);
}
