using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Danh mục ca thi (khung giờ cố định trong ngày): một trang gồm danh sách và form thêm / sửa
[Area("Admin")]
[Authorize(Policy = Quyen.DeThiMoiGiangVien)]
public class CaThiController : Controller
{
    private readonly IDanhMucThiService _danhMucThiService;

    public CaThiController(IDanhMucThiService danhMucThiService)
    {
        _danhMucThiService = danhMucThiService;
    }

    // GET: /Admin/CaThi?id=3 (id: ca đang sửa)
    public async Task<IActionResult> Index(int? id)
    {
        var ca = (await _danhMucThiService.GetCaThiAsync()).FirstOrDefault(x => x.Id == id);
        return await TrangAsync(ca ?? new CaThi { GioBatDau = new TimeOnly(7, 0), GioKetThuc = new TimeOnly(9, 0) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(CaThi ca)
    {
        if (ModelState.IsValid)
        {
            if (await _danhMucThiService.LuuCaThiAsync(ca) is { } loi)
            {
                ModelState.AddModelError(string.Empty, loi);
            }
            else
            {
                TempData["success"] = $"Đã lưu {ca.TenCa}";
                return RedirectToAction(nameof(Index));
            }
        }
        return await TrangAsync(ca);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var (success, message) = await _danhMucThiService.XoaCaThiAsync(id);
        TempData[success ? "success" : "error"] = message;
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> TrangAsync(CaThi dangSua)
    {
        ViewData["CaThis"] = await _danhMucThiService.GetCaThiAsync();
        return View("Index", dangSua);
    }
}
