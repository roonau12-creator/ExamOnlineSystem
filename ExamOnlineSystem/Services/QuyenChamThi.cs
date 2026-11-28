using System.Security.Claims;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Utility;

namespace ExamOnlineSystem.Services;

// Phạm vi lịch thi người đang đăng nhập được chấm và xác nhận kết quả
public static class QuyenChamThi
{
    // null = mọi lịch thi (quản trị viên, cán bộ quản lý thi); ngược lại: lịch mình phụ trách hoặc được phân công chấm
    public static async Task<HashSet<int>?> LichDuocChamAsync(this IChamThiService service, ClaimsPrincipal user)
    {
        if (!user.CoQuyen(Quyen.KetQuaChamBai))
        {
            return new HashSet<int>();
        }
        if (user.QuanLyMoiDeThi())
        {
            return null;
        }
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId == null ? new HashSet<int>() : await service.GetLichDuocChamAsync(userId);
    }

    public static async Task<bool> DuocChamAsync(this IChamThiService service, ClaimsPrincipal user, int lichThiId)
    {
        var duocCham = await service.LichDuocChamAsync(user);
        return duocCham == null || duocCham.Contains(lichThiId);
    }

    // Xác nhận kết quả: người quản lý mọi lịch thi, hoặc giảng viên phụ trách lịch (giám khảo thì không)
    public static async Task<bool> DuocXacNhanAsync(this IChamThiService service, ClaimsPrincipal user, int lichThiId)
    {
        if (!user.CoQuyen(Quyen.KetQuaXacNhan))
        {
            return false;
        }
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return user.QuanLyMoiDeThi() ||
               (userId != null && await service.LaGiangVienPhuTrachAsync(lichThiId, userId));
    }
}
