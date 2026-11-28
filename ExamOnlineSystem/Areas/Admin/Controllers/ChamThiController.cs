using System.Security.Claims;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Chấm bài tự luận, sửa điểm và xử lý phúc khảo của các lịch thi mình được chấm
[Area("Admin")]
[Authorize(Policy = Quyen.KetQuaChamBai)]
public class ChamThiController : Controller
{
    private readonly IChamThiService _chamThiService;
    private readonly HinhAnhCauHoiStorage _hinhAnh;
    private readonly UserManager<ApplicationUser> _userManager;

    public ChamThiController(IChamThiService chamThiService, HinhAnhCauHoiStorage hinhAnh,
        UserManager<ApplicationUser> userManager)
    {
        _chamThiService = chamThiService;
        _hinhAnh = hinhAnh;
        _userManager = userManager;
    }

    // GET: /Admin/ChamThi
    public async Task<IActionResult> Index()
    {
        return View(await _chamThiService.GetDanhSachAsync(await _chamThiService.LichDuocChamAsync(User)));
    }

    // GET: /Admin/ChamThi/Lich/5 - các bài đã nộp và yêu cầu phúc khảo của một lịch thi
    public async Task<IActionResult> Lich(int id)
    {
        var vm = await _chamThiService.GetLichAsync(id);
        if (vm == null)
        {
            return NotFound();
        }
        return await _chamThiService.DuocChamAsync(User, id) ? View(vm) : Forbid();
    }

    // GET: /Admin/ChamThi/Bai/7 (id = Id lượt thi)
    public async Task<IActionResult> Bai(int id)
    {
        if (await KiemTraQuyenBaiAsync(id) is { } tuChoi)
        {
            return tuChoi;
        }
        return View(await _chamThiService.GetBaiAsync(id));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(int id, List<ChamCauVM> cau, string? lyDo, bool tiep)
    {
        if (await KiemTraQuyenBaiAsync(id) is { } tuChoi)
        {
            return tuChoi;
        }
        var (userId, ten) = await NguoiChamAsync();
        var (success, message) = await _chamThiService.LuuDiemAsync(id, cau, lyDo, userId, ten);
        if (!success)
        {
            return await TraLaiFormAsync(id, cau, lyDo, message);
        }
        TempData["success"] = message;
        if (tiep && (await _chamThiService.GetBaiAsync(id))?.BaiTiepTheoId is { } tiepTheo)
        {
            return RedirectToAction(nameof(Bai), new { id = tiepTheo });
        }
        return RedirectToAction(nameof(Bai), new { id });
    }

    // GET: /Admin/ChamThi/HinhAnh/12 (id = Id câu hỏi trong lượt thi) - ảnh minh họa cho người chấm
    public async Task<IActionResult> HinhAnh(int id)
    {
        var (lichThiId, tenFile) = await _chamThiService.GetHinhAnhAsync(id);
        if (lichThiId == null || !await _chamThiService.DuocChamAsync(User, lichThiId.Value))
        {
            return NotFound();
        }
        var duongDan = _hinhAnh.DuongDan(tenFile);
        if (duongDan == null || !System.IO.File.Exists(duongDan))
        {
            return NotFound();
        }
        return PhysicalFile(duongDan, HinhAnhCauHoiStorage.ContentType(tenFile!));
    }

    // null = được chấm bài này
    private async Task<IActionResult?> KiemTraQuyenBaiAsync(int lanThiId)
    {
        var lichThiId = await _chamThiService.GetLichThiIdAsync(lanThiId);
        if (lichThiId == null)
        {
            return NotFound();
        }
        return await _chamThiService.DuocChamAsync(User, lichThiId.Value) ? null : Forbid();
    }

    // Dữ liệu sai: hiện lại trang chấm, giữ những gì người chấm đã nhập
    private async Task<IActionResult> TraLaiFormAsync(int lanThiId, List<ChamCauVM> cau, string? lyDo, string loi)
    {
        ViewData["Loi"] = loi;
        ViewData["Nhap"] = cau.GroupBy(c => c.CauHoiLanThiId).ToDictionary(g => g.Key, g => g.Last());
        ViewData["LyDo"] = lyDo;
        return View(nameof(Bai), await _chamThiService.GetBaiAsync(lanThiId));
    }

    private async Task<(string UserId, string Ten)> NguoiChamAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return (userId, string.IsNullOrWhiteSpace(user?.HoTen) ? user?.Email ?? userId : user.HoTen);
    }
}
