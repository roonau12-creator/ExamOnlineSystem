using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Admin bật/tắt quyền cho từng vai trò. Cố định chỉ Admin vào được (không phải quyền cấu hình được).
[Area("Admin")]
[Authorize(Roles = SD.Role_Admin)]
public class PhanQuyenController : Controller
{
    private readonly IPhanQuyenService _phanQuyenService;
    private readonly ILogger<PhanQuyenController> _logger;

    public PhanQuyenController(IPhanQuyenService phanQuyenService, ILogger<PhanQuyenController> logger)
    {
        _phanQuyenService = phanQuyenService;
        _logger = logger;
    }

    // GET: /Admin/PhanQuyen
    public async Task<IActionResult> Index() => View(await _phanQuyenService.LayTatCaAsync());

    // POST: /Admin/PhanQuyen - mỗi ô được tích gửi lên một giá trị "VaiTro|MaQuyen"
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(List<string> chon)
    {
        var theoVaiTro = chon
            .Select(x => x.Split('|', 2))
            .Where(x => x.Length == 2)
            .GroupBy(x => x[0], x => x[1])
            .ToDictionary(g => g.Key, g => (IEnumerable<string>)g.ToList());

        return await LuuAsync(theoVaiTro, "Đã lưu phân quyền");
    }

    // POST: /Admin/PhanQuyen/KhoiPhuc
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KhoiPhuc() =>
        await LuuAsync(Quyen.MacDinh.ToDictionary(x => x.Key, x => (IEnumerable<string>)x.Value),
            "Đã khôi phục quyền mặc định");

    private async Task<IActionResult> LuuAsync(Dictionary<string, IEnumerable<string>> theoVaiTro, string thongBao)
    {
        var (success, errors) = await _phanQuyenService.LuuAsync(theoVaiTro);
        if (success)
        {
            _logger.LogInformation("{NguoiDung}: {ThongBao}", User.Identity?.Name, thongBao);
            TempData["success"] = thongBao + ". Người đang đăng nhập nhận quyền mới sau khoảng 1 phút";
        }
        else
        {
            TempData["error"] = string.Join("; ", errors);
        }
        return RedirectToAction(nameof(Index));
    }
}
