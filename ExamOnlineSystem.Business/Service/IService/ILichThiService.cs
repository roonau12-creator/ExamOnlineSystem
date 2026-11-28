using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

public interface ILichThiService
{
    // Danh sách lịch thi kèm đề, môn, giáo viên, các lớp tham gia và số sinh viên; sắp theo thời gian bắt đầu
    Task<List<LichThiListItemVM>> GetAllLichThiAsync();

    // Số lịch thi đang dùng đề (để chặn hủy phát hành / xóa đề)
    Task<int> CountLichThiTheoDeAsync(int deThiId);

    // Các lớp (kèm khoa, sĩ số) để chọn vào lịch thi; sắp theo khoa rồi tên lớp
    Task<List<LopChonVM>> GetLopChoLichThiAsync();

    // Lịch thi khác có khung giờ giao với [batDau, ketThuc] (UTC) và có chung lớp; boQuaId: bỏ qua chính lịch đang sửa
    Task<List<TrungLichVM>> GetLichTrungGioAsync(IEnumerable<int> lopIds, DateTime batDau, DateTime ketThuc, int? boQuaId = null);

    // Tạo lịch thi cùng lớp tham gia và phòng; thêm thí sinh, đánh số báo danh, xếp phòng
    Task<LichThi> CreateLichThiAsync(LichThi lichThi, IEnumerable<int> lopIds, IEnumerable<int> phongIds);

    // Lịch thi kèm các dòng lớp tham gia (không theo dõi; thời gian Kind=Utc)
    Task<LichThi?> GetLichThiByIdAsync(int id);

    // Cập nhật lịch thi (giữ nguyên giáo viên phụ trách, ngày tạo, tình trạng), đồng bộ lớp và phòng.
    // Đổi lớp hoặc phòng khi chưa ai vào thi thì chia lại phòng
    Task UpdateLichThiAsync(LichThi lichThi, IEnumerable<int> lopIds, IEnumerable<int> phongIds);

    // Đồng bộ sinh viên còn thiếu từ các lớp tham gia vào SinhVienDuThi và trả về danh sách dự thi của lịch thi
    Task<List<SinhVienDuThi>> GetSinhVienDuThiByLichThiAsync(int lichThiId);

    // Xóa lịch thi
    Task DeleteLichThiAsync(int id);

    // Id các lịch thi tài khoản được phân công coi thi
    Task<HashSet<int>> GetLichThiDuocPhanCongAsync(string userId);

    // Giám thị đã phân công cho lịch thi, sắp theo họ tên
    Task<List<GiamThiVM>> GetGiamThiAsync(int lichThiId);

    // Tài khoản đang hoạt động mang vai trò Giám thị (để chọn phân công)
    Task<List<GiamThiVM>> GetUngVienGiamThiAsync();

    // Thay danh sách giám thị (userId -> phòng coi, null = chưa gắn phòng). Trả về lý do nếu không lưu được:
    // người mới không hợp lệ hoặc trùng giờ, phòng không thuộc lịch
    Task<string?> LuuGiamThiAsync(int lichThiId, IReadOnlyDictionary<string, int?> phanCong);

    // Trùng phòng, giám thị, thí sinh thêm riêng với lịch khác chưa hủy trong khung giờ (UTC).
    // Trùng theo lớp kiểm tra bằng GetLichTrungGioAsync
    Task<List<XungDotVM>> GetXungDotAsync(int? lichThiId, IEnumerable<int> lopIds, IEnumerable<int> phongIds,
        DateTime batDau, DateTime ketThuc);

    // Số thí sinh dự kiến khi lịch gồm các lớp này (đã trừ người bị loại, cộng người thêm riêng)
    Task<int> DemThiSinhAsync(int? lichThiId, IEnumerable<int> lopIds);

    // Đã có thí sinh bắt đầu làm bài
    Task<bool> DaCoNguoiThiAsync(int lichThiId);

    // Phòng của lịch thi, theo mã phòng
    Task<List<PhongThi>> PhongCuaLichAsync(int lichThiId);

    // Đánh số báo danh và chia thí sinh vào phòng
    Task<(int SoThiSinh, int ChuaCoPhong)> ChiaPhongAsync(int lichThiId, bool chiaDeu);

    // Thêm một sinh viên (kể cả ngoài lớp, hoặc đã bị loại) vào danh sách dự thi
    Task<(bool Success, string Message)> ThemThiSinhAsync(int lichThiId, string maSinhVien);

    // Bỏ thí sinh chưa vào thi; người thuộc lớp tham gia bị ghi vào danh sách loại kèm lý do
    Task<(bool Success, string Message)> BoThiSinhAsync(int lichThiId, int duThiId, string? lyDo);

    Task<List<SinhVienBiLoai>> GetBiLoaiAsync(int lichThiId);

    // Đổi TinhTrangLichThi; lý do chỉ lưu khi hủy
    Task DoiTinhTrangAsync(int lichThiId, int tinhTrang, string? lyDoHuy);
}
