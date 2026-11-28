using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Danh mục phòng thi: một trang gồm danh sách và form thêm / sửa
[Area("Admin")]
[Authorize(Policy = Quyen.DeThiMoiGiangVien)]
public class PhongThiController : Controller
{
    private readonly IDanhMucThiService _danhMucThiService;

    public PhongThiController(IDanhMucThiService danhMucThiService)
    {
        _danhMucThiService = danhMucThiService;
    }

    // GET: /Admin/PhongThi?id=3 (id: phòng đang sửa)
    public async Task<IActionResult> Index(int? id)
    {
        var p = (await _danhMucThiService.GetPhongAsync()).FirstOrDefault(x => x.Id == id);
        return await TrangAsync(p == null
            ? new PhongThi()
            : new PhongThi
            {
                Id = p.Id, MaPhong = p.MaPhong, TenPhong = p.TenPhong, DiaDiem = p.DiaDiem,
                SucChua = p.SucChua, DangSuDung = p.DangSuDung
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(PhongThi phong)
    {
        if (ModelState.IsValid)
        {
            if (await _danhMucThiService.LuuPhongAsync(phong) is { } loi)
            {
                ModelState.AddModelError(nameof(phong.MaPhong), loi);
            }
            else
            {
                TempData["success"] = $"Đã lưu phòng {phong.MaPhong}";
                return RedirectToAction(nameof(Index));
            }
        }
        return await TrangAsync(phong);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var (success, message) = await _danhMucThiService.XoaPhongAsync(id);
        TempData[success ? "success" : "error"] = message;
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> TrangAsync(PhongThi dangSua)
    {
        ViewData["Phongs"] = await _danhMucThiService.GetPhongAsync();
        ViewData["SoLich"] = await _danhMucThiService.DemLichTheoPhongAsync();
        return View("Index", dangSua);
    }
}
