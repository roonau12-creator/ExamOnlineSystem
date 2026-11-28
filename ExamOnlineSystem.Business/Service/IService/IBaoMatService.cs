using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Business.Service.IService;

// Cảnh báo truy cập bất thường, đăng nhập thất bại và chặn IP
public interface IBaoMatService
{
    // Ghi các đợt cảnh báo mới / thay đổi từ bộ đếm trong bộ nhớ xuống database
    Task LuuCanhBaoAsync();

    // Lưu một lần đăng nhập thất bại và tính vào bộ đếm dò mật khẩu của IP
    Task GhiNhanDangNhapThatBaiAsync(string ip, string email, LyDoDangNhapThatBai lyDo, string userAgent);

    // Các cảnh báo trong soGio giờ gần nhất
    Task<CanhBaoTrangVM> GetCanhBaoAsync(int soGio);

    // Số IP chưa bị chặn có cảnh báo trong 24 giờ qua (huy hiệu trên menu)
    Task<int> DemIpCanhBaoAsync();

    // Đăng nhập thất bại trong soGio giờ gần nhất; diaChiIp trống thì lấy mọi IP
    Task<DangNhapThatBaiTrangVM> GetDangNhapThatBaiAsync(int soGio, string? diaChiIp, int soLanToiThieu);

    Task<IpBiChanTrangVM> GetIpBiChanAsync(string? diaChiIp, string ipCuaBan);

    // soGio = 0: chặn đến khi gỡ. IP đang bị chặn thì cập nhật lý do và thời hạn.
    // Từ chối IP của máy chủ và IP của chính người đang thao tác
    Task<(bool ThanhCong, string ThongBao)> ChanIpAsync(string? diaChiIp, string? lyDo, int soGio,
        string nguoiChan, string ipCuaBan);

    Task<(bool ThanhCong, string ThongBao)> GoChanIpAsync(int id);
}
