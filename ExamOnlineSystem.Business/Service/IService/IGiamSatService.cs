using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

// Giám sát thi: nhận tín hiệu từ trang làm bài, ghi sự kiện, ảnh webcam và dữ liệu cho trang theo dõi.
// Thao tác của giám thị (nhắc, đình chỉ, cộng giờ) nằm ở ILamBaiService
public interface IGiamSatService
{
    // ===== Phía thí sinh: mọi hàm chỉ nhận lượt thi của chính sinh viên đó =====

    // Ghi một lần mở trang làm bài
    Task GhiMoTrangAsync(int sinhVienId, int lanThiId, string ip, string trinhDuyet);

    // Tín hiệu định kỳ: ghi mất / có lại kết nối, đổi IP, thiết bị khác, camera; trả về giờ còn lại và lời nhắc
    Task<TinHieuVM> NhanTinHieuAsync(int sinhVienId, int lanThiId, TinHieuGuiLenVM guiLen, string ip, string trinhDuyet);

    // Sự kiện bất thường do trình duyệt phát hiện; ma là một trong các mã cố định
    Task<bool> GhiSuKienAsync(int sinhVienId, int lanThiId, string? ma);

    // Lượt thi có được nhận thêm ảnh webcam lúc này không
    Task<bool> DuocNhanAnhAsync(int sinhVienId, int lanThiId);
    Task LuuAnhAsync(int lanThiId, string tenFile, LyDoChupAnh lyDo);

    // Tác vụ nền: ghi nhận các lượt đang làm đã im lặng quá lâu
    Task DanhDauMatKetNoiAsync();

    // ===== Phía người coi thi (nơi gọi kiểm tra quyền) =====

    // Lịch đang / sắp thi, vừa kết thúc hoặc còn bài đang làm; duocXem = null là mọi lịch
    Task<List<LichGiamSatVM>> GetLichGiamSatAsync(HashSet<int>? duocXem);

    Task<TheoDoiThiVM> GetTheoDoiAsync(int lichThiId);

    Task<ThiSinhGiamSatVM?> GetThiSinhAsync(int sinhVienDuThiId, int? lanThiId);

    // Người này có coi thi lịch đó không, và được phân công phòng nào (null = không gắn phòng)
    Task<(bool LaGiamThi, int? PhongThiId)> GetPhanCongAsync(int lichThiId, string userId);

    // Thí sinh của một lượt thi thuộc lịch nào, phòng nào
    Task<(int LichThiId, int SinhVienDuThiId, int? PhongThiId)?> GetViTriAsync(int lanThiId);

    Task<(int LanThiId, string TenFile)?> GetAnhAsync(int anhId);

    // Xóa mọi ảnh webcam của một lịch thi; trả về các file cần xóa trên đĩa
    Task<List<(int LanThiId, string TenFile)>> XoaAnhAsync(int lichThiId);
}
