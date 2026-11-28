using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

// Thông báo của người dùng. Mọi thao tác đều giới hạn theo userId của người đang đăng nhập.
public interface IThongBaoService
{
    Task<ThongBaoTrangVM> GetTrangAsync(string userId, BoLocThongBao loc);

    Task<ChuongThongBaoVM> GetChuongAsync(string userId, int soMoiNhat = 6);

    Task<int> DemChuaDocAsync(string userId);

    // Trả về đường dẫn của thông báo (để mở trang liên quan); null nếu không tìm thấy
    Task<(bool TimThay, string? DuongDan)> DanhDauDaDocAsync(string userId, int id);

    Task<int> DanhDauTatCaDaDocAsync(string userId);

    Task<bool> XoaAsync(string userId, int id);

    // Gửi thông báo chung cho các tài khoản (khóa: chống gửi trùng cho cùng một tài khoản)
    Task<int> GuiAsync(IEnumerable<string> userIds, int loai, string tieuDe, string noiDung, string? duongDan, string? khoa = null);

    // Sinh thông báo từ dữ liệu thi: lịch mới, lịch hủy, nhắc lịch, kết quả công bố, tiến trình phúc khảo.
    // Chạy lặp lại không tạo trùng (mỗi sự kiện có một khóa riêng cho từng tài khoản).
    Task<int> DongBoThongBaoThiAsync(DateTime bayGio);
}
