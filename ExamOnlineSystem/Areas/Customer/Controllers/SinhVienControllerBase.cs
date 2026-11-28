using System.Security.Claims;
using ExamOnlineSystem.Business.Service.IService;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Customer.Controllers;

// Cơ sở cho các trang của cổng sinh viên: luôn làm việc trên hồ sơ của tài khoản đang đăng nhập,
// không bao giờ nhận mã sinh viên từ URL.
public abstract class SinhVienControllerBase : Controller
{
    protected readonly ISinhVienService SinhVienService;

    protected SinhVienControllerBase(ISinhVienService sinhVienService)
    {
        SinhVienService = sinhVienService;
    }

    protected string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    protected async Task<int?> LaySinhVienIdAsync()
    {
        var userId = UserId;
        return userId == null ? null : await SinhVienService.GetSinhVienIdByUserIdAsync(userId);
    }

    // Tài khoản có vai trò Sinh viên nhưng chưa gắn hồ sơ
    protected IActionResult KhongCoHoSo() => View("~/Areas/Customer/Views/HoSo/KhongCoHoSo.cshtml");

    protected bool LaAjax => Request.Headers.XRequestedWith == "XMLHttpRequest";
}
