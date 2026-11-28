using System.Security.Claims;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Utility;

namespace ExamOnlineSystem.Services;

// Quyền thao tác trên thí sinh của một lịch thi: nhắc, đình chỉ, cộng giờ, cho thi tiếp, xem nhật ký và ảnh.
// Chỉ xem danh sách theo dõi thì theo quyền xem lịch thi (QuyenLichThi)
public record PhamViGiamSat(bool Duoc, int? PhongThiId)
{
    public static readonly PhamViGiamSat Khong = new(false, null);

    // Giám thị được gắn phòng chỉ thao tác với thí sinh phòng mình (và thí sinh chưa xếp phòng)
    public bool DuocVoi(int? phongThiSinh) =>
        Duoc && (PhongThiId == null || phongThiSinh == null || phongThiSinh == PhongThiId);
}

public static class QuyenGiamSat
{
    // Mọi thí sinh: quản trị / cán bộ quản lý thi, giảng viên phụ trách. Giám thị được phân công: theo phòng
    public static async Task<PhamViGiamSat> PhamViGiamSatAsync(this IGiamSatService service, IChamThiService chamThi,
        ClaimsPrincipal user, int lichThiId)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null || !user.CoQuyen(Quyen.KetQuaTheoDoi))
        {
            return PhamViGiamSat.Khong;
        }
        if (user.QuanLyMoiDeThi() || await chamThi.LaGiangVienPhuTrachAsync(lichThiId, userId))
        {
            return new PhamViGiamSat(true, null);
        }
        var (laGiamThi, phong) = await service.GetPhanCongAsync(lichThiId, userId);
        return laGiamThi ? new PhamViGiamSat(true, phong) : PhamViGiamSat.Khong;
    }
}
