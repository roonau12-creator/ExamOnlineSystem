using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

// Làm bài thi của sinh viên: mở lượt thi, lưu bài theo từng câu và nộp bài (chấm tự động phần trắc nghiệm).
// Mọi phương thức đều nhận sinhVienId và chỉ làm việc trên dữ liệu của chính sinh viên đó.
public interface ILamBaiService
{
    // Mở lượt làm bài: kiểm tra lại điều kiện vào thi, tiếp tục lượt đang làm dở hoặc tạo lượt mới
    // (sao chép đề thành câu hỏi / đáp án của lần thi). Trả về Id lần thi khi thành công.
    // SaiMatKhau = true khi bị từ chối vì sai mật khẩu vào thi (nơi gọi dùng để giới hạn số lần thử)
    Task<(bool Success, string Message, int LanThiId, bool SaiMatKhau)> BatDauAsync(int sinhVienId, int lichThiId,
        string? matKhau, bool dongY, bool dongYCamera = false);

    // Dữ liệu trang làm bài (không chứa đáp án đúng). Hết giờ thì tự nộp trước khi trả về.
    // null = lần thi không thuộc sinh viên này hoặc không tồn tại.
    Task<LamBaiVM?> GetBaiLamAsync(int sinhVienId, int lanThiId);

    // Lưu bài làm của một câu: danh sách đáp án đã chọn (trắc nghiệm) hoặc nội dung trả lời (tự luận).
    // Trả về số câu đã làm sau khi lưu để trang cập nhật tiến độ.
    Task<(bool Success, string Message, int SoCauDaLam)> LuuCauAsync(int sinhVienId, int lanThiId,
        int cauHoiLanThiId, List<int> dapAnLanThiIds, string? noiDungTraLoi);

    // Nộp bài: chấm tự động các câu trắc nghiệm, đóng lượt thi và cập nhật trạng thái dự thi.
    // tuDong = true khi hết giờ (trạng thái lần thi là "Hết giờ" thay vì "Đã nộp bài").
    Task<(bool Success, string Message)> NopBaiAsync(int sinhVienId, int lanThiId, bool tuDong);

    // Đình chỉ lượt thi vì sinh viên mở / chuyển sang tab khác: khóa bài (trạng thái "Đình chỉ"),
    // chấm phần đã lưu và không cho vào thi lại.
    // Ghi một lần rời trang làm bài theo quy tắc của kỳ thi; DinhChi = true khi lượt thi vừa bị khóa
    Task<(bool Success, string Message, bool DinhChi, int ConLai)> GhiNhanRoiTabAsync(int sinhVienId, int lanThiId);

    // Các lượt thi còn mở nhưng đã quá giờ phải nộp (của mọi sinh viên, cho tác vụ nền)
    Task<List<int>> GetBaiHetGioAsync();

    // Nộp và chấm một lượt thi nếu đã quá giờ; false nếu chưa hết giờ hoặc đã đóng
    Task<bool> DongBaiHetGioAsync(int lanThiId);

    // Kết quả ngay sau khi nộp; null nếu lần thi không thuộc sinh viên hoặc chưa nộp
    Task<KetQuaLamBaiVM?> GetKetQuaAsync(int sinhVienId, int lanThiId);

    // Tên file ảnh minh họa của một câu trong lần thi của chính sinh viên (null = không có)
    Task<string?> GetTenFileHinhAnhAsync(int sinhVienId, int cauHoiLanThiId);

    // ===== Thao tác của giám thị trên một lượt thi (nơi gọi kiểm tra quyền trước) =====
    // nguoi = tên người thao tác, được ghi vào nhật ký của lượt thi

    // Gửi lời nhắc: thí sinh thấy trên trang làm bài ở tín hiệu kế tiếp
    Task<(bool Success, string Message)> CanhBaoAsync(int lanThiId, string? noiDung, string nguoi);

    // Khóa bài ngay, chấm phần đã lưu, không cho thi tiếp
    Task<(bool Success, string Message)> DinhChiAsync(int lanThiId, string? lyDo, string nguoi);

    // Hủy đình chỉ để thí sinh làm tiếp đúng lượt đó, kèm số phút bù
    Task<(bool Success, string Message)> ChoThiTiepAsync(int lanThiId, int phutThem, string? lyDo, string nguoi);

    // Cộng thêm giờ cho lượt đang làm
    Task<(bool Success, string Message)> CongGioAsync(int lanThiId, int phutThem, string? lyDo, string nguoi);
}
