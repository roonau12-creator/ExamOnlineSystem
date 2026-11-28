using System.Security.Claims;

namespace ExamOnlineSystem.Utility;

// Kiểm tra quyền của người đang đăng nhập.
// Ở view dùng để ẩn/hiện giao diện; controller vẫn phải gắn [Authorize(Policy = Quyen.X)].
public static class PhanQuyen
{
    // Admin có mọi quyền quản trị (không bị tự khóa mất quyền), riêng quyền dự thi thì không
    public static bool CoQuyen(this ClaimsPrincipal user, string quyen) =>
        (quyen != Quyen.DuThi && user.IsInRole(SD.Role_Admin)) || user.HasClaim(Quyen.LoaiClaim, quyen);

    // Sửa được đề thi, lịch thi của mọi giảng viên
    public static bool QuanLyMoiDeThi(this ClaimsPrincipal user) => user.CoQuyen(Quyen.DeThiMoiGiangVien);

    public static bool LaThiSinh(this ClaimsPrincipal user) => user.CoQuyen(Quyen.DuThi);

    // Controller mở đầu tiên trong khu quản trị; null = không được vào khu quản trị
    public static string? TrangQuanTri(this ClaimsPrincipal user)
    {
        if (user.IsInRole(SD.Role_Admin))
        {
            return "Khoa";
        }
        return user.CoQuyen(Quyen.DanhMucQuanLy) ? "HocPhan"
            : user.CoQuyen(Quyen.DeThiQuanLy) ? "DeThi"
            : user.CoQuyen(Quyen.LichThiXem) ? "LichThi"
            : user.CoQuyen(Quyen.KetQuaChamBai) ? "ChamThi"
            : user.CoQuyen(Quyen.SinhVienQuanLy) ? "SinhVien"
            : user.CoQuyen(Quyen.CauHoiQuanLy) ? "CauHoi"
            : user.CoQuyen(Quyen.ThongKeXem) ? "ThongKe"
            : null;
    }
}
