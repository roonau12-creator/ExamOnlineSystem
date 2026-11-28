namespace ExamOnlineSystem.Business.Service.IService;

public interface IPhanQuyenService
{
    // Tạo vai trò còn thiếu và cấp quyền mặc định cho vai trò chưa từng được cấu hình
    Task KhoiTaoMacDinhAsync();

    // Vai trò (trừ Admin) -> các mã quyền đang được cấp
    Task<Dictionary<string, HashSet<string>>> LayTatCaAsync();

    // Thay toàn bộ quyền của các vai trò (trừ Admin); vai trò không có trong chon nghĩa là bỏ hết quyền
    Task<(bool Success, IEnumerable<string> Errors)> LuuAsync(IReadOnlyDictionary<string, IEnumerable<string>> chon);
}
