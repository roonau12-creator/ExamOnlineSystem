using System.Security.Claims;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Utility;

namespace ExamOnlineSystem.Services;

// Phạm vi lịch thi người đang đăng nhập được xem
public static class QuyenLichThi
{
    // null = mọi lịch thi; ngược lại chỉ các lịch được phân công coi thi
    public static async Task<HashSet<int>?> LichThiDuocXemAsync(this ILichThiService service, ClaimsPrincipal user)
    {
        if (user.CoQuyen(Quyen.LichThiXemTatCa))
        {
            return null;
        }
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId == null ? new HashSet<int>() : await service.GetLichThiDuocPhanCongAsync(userId);
    }

    public static async Task<bool> DuocXemLichThiAsync(this ILichThiService service, ClaimsPrincipal user, int lichThiId)
    {
        var duocXem = await service.LichThiDuocXemAsync(user);
        return duocXem == null || duocXem.Contains(lichThiId);
    }
}
