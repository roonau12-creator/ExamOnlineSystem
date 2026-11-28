using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

public interface IThongKeService
{
    // Tổng số thí sinh, kỳ thi, lượt thi, đạt / không đạt, điểm trung bình theo khoa, môn học, kỳ thi
    Task<ThongKeKetQuaVM> GetThongKeKetQuaAsync(BoLocThongKeKetQua loc);

    // Dashboard tổng quan: gộp 12 nhóm số liệu của toàn hệ thống (tài khoản, giảng viên, sinh viên,
    // khoa, bộ môn, môn học, đề thi, lịch thi, lượt dự thi, kết quả chấm), biểu đồ theo
    // tháng – học kỳ – năm học và danh sách hoạt động gần đây
    Task<ThongKeDashboardVM> GetDashboardAsync();

    // Thống kê lượt truy cập website: hôm nay / tuần / tháng / năm hiện tại,
    // kèm chuỗi mốc theo kiểu đang xem (30 ngày, 12 tuần, 12 tháng hoặc 5 năm gần nhất)
    // cùng 10 trang nhiều lượt nhất, phân bố theo thiết bị / trình duyệt / hệ điều hành trong khoảng đó
    Task<ThongKeTruyCapVM> GetThongKeTruyCapAsync(KieuThongKeTruyCap kieu);

    // Danh sách IP đã truy cập trong khoảng của kiểu đang xem (30 ngày, 12 tuần, 12 tháng hoặc 5 năm),
    // hoặc trong đúng một ngày nếu có ngay, kèm số lượt, số trang, lần đầu / lần cuối, thiết bị dùng
    // ở lần cuối, số liệu từng ngày và các IP có số lượt trong một phút / một giờ chạm ngưỡng
    Task<ThongKeDiaChiIpVM> GetThongKeDiaChiIpAsync(KieuThongKeTruyCap kieu, DateTime? ngay,
        int nguongPhut, int nguongGio);

    // Mọi trang đã được truy cập trong khoảng của kiểu đang xem
    // kèm số lượt, số khách và lần đầu / lần cuối.
    // diaChiIp: null lấy mọi khách, khác null chỉ lấy các trang IP đó đã mở.
    // ngay: khác null thì chỉ lấy đúng ngày đó
    Task<ThongKeTrangDaTruyCapVM> GetThongKeTrangDaTruyCapAsync(KieuThongKeTruyCap kieu, string? diaChiIp = null,
        DateTime? ngay = null);

    // Thời gian từng lượt truy cập, mới nhất trước, chia trang kết quả.
    // Bỏ trống ngày thì lấy 7 ngày gần nhất; diaChiIp trống thì lấy mọi IP
    Task<ThongKeThoiGianTruyCapVM> GetThongKeThoiGianTruyCapAsync(DateTime? tuNgay, DateTime? denNgay,
        string? diaChiIp, int trang);

    // Sinh viên đăng nhập: hôm nay / tuần / tháng / năm hiện tại, chuỗi mốc theo kiểu đang xem
    // và số lần đăng nhập của từng sinh viên trong khoảng đó
    Task<ThongKeDangNhapVM> GetThongKeDangNhapAsync(KieuThongKeTruyCap kieu);

    // Số lượt thi: hôm nay / tuần / tháng / năm hiện tại, chuỗi mốc theo kiểu đang xem
    // và số lượt thi của từng lịch thi trong khoảng đó
    Task<ThongKeLuotThiVM> GetThongKeLuotThiAsync(KieuThongKeTruyCap kieu);

    // Người đang online: số lượng theo vai trò, số khách và danh sách tài khoản
    Task<ThongKeOnlineVM> GetThongKeOnlineAsync();

    // Thống kê toàn bộ giảng viên: câu hỏi, đề thi, lịch thi, lớp học phần, kết quả thi;
    // kèm số liệu gộp theo khoa và bộ môn
    Task<ThongKeGiaoVienTongQuanVM> GetThongKeGiaoVienAsync();

    // Thống kê chi tiết một giảng viên kèm danh sách đề thi, lịch thi, lớp học phần, danh mục câu hỏi.
    // null khi không tìm thấy giảng viên.
    Task<ThongKeGiaoVienChiTietVM?> GetThongKeGiaoVienByIdAsync(int giaoVienId);

    // Thống kê toàn bộ sinh viên: lịch thi được giao, bài đã nộp, điểm trung bình, xếp loại,
    // lớp học phần; kèm số liệu gộp theo khoa và lớp
    Task<ThongKeSinhVienTongQuanVM> GetThongKeSinhVienAsync();

    // Thống kê chi tiết một sinh viên kèm kết quả từng lịch thi và lớp học phần đã đăng ký.
    // null khi không tìm thấy sinh viên.
    Task<ThongKeSinhVienChiTietVM?> GetThongKeSinhVienByIdAsync(int sinhVienId);

    // Thống kê toàn bộ khoa: tổ chức / nhân sự, chương trình - ngân hàng đề và kết quả thi
    Task<ThongKeKhoaTongQuanVM> GetThongKeKhoaAsync();

    // Thống kê chi tiết một khoa kèm danh sách bộ môn, lớp và môn học.
    // null khi không tìm thấy khoa.
    Task<ThongKeKhoaChiTietVM?> GetThongKeKhoaByIdAsync(int khoaId);

    // Thống kê toàn bộ bộ môn: nhân sự, chương trình - ngân hàng đề và kết quả thi
    Task<ThongKeBoMonTongQuanVM> GetThongKeBoMonAsync();

    // Thống kê chi tiết một bộ môn kèm danh sách giảng viên và môn học.
    // null khi không tìm thấy bộ môn.
    Task<ThongKeBoMonChiTietVM?> GetThongKeBoMonByIdAsync(int boMonId);
}
