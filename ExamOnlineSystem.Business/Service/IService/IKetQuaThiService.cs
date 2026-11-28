using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

public interface IKetQuaThiService
{
    // Tổng hợp kết quả của tất cả lịch thi (mới nhất trước): số sinh viên theo trạng thái,
    // điểm trung bình / cao nhất / thấp nhất và số bài đạt
    Task<List<KetQuaThiListItemVM>> GetTongHopKetQuaAsync();

    // Kết quả chi tiết của một lịch thi: danh sách sinh viên kèm điểm và phân bố điểm.
    // null khi không tìm thấy lịch thi.
    Task<KetQuaThiChiTietVM?> GetKetQuaByLichThiAsync(int lichThiId);

    // Bài làm của một lần thi: từng câu hỏi, đáp án sinh viên đã chọn và đáp án đúng.
    // null khi không tìm thấy lần thi.
    Task<BaiThiChiTietVM?> GetBaiThiAsync(int lanThiId);

    // Kết quả từng sinh viên ở từng lịch thi đã công bố lịch, theo bộ lọc. chiLich: giới hạn lịch được xem
    // (null = tất cả); chiDaCongBo: chỉ lịch đã xác nhận kết quả; toiDa: số dòng trả về, TongSo là tổng khớp lọc
    Task<(List<DongKetQuaVM> Dong, int TongSo)> TraCuuAsync(BoLocKetQua loc, HashSet<int>? chiLich,
        int? sinhVienId, bool chiDaCongBo, int? toiDa = null);

    // Số câu đúng / sai / một phần / bỏ trống của các lượt thi đã nộp
    Task<Dictionary<int, ThongKeCauVM>> GetThongKeCauAsync(IEnumerable<int> lanThiIds);

    // Bài đã làm cho chính sinh viên xem (không có đáp án đúng); null nếu không phải bài của họ hoặc chưa công bố
    Task<BaiCuaToiVM?> GetBaiCuaSinhVienAsync(int sinhVienId, int lanThiId);
}
