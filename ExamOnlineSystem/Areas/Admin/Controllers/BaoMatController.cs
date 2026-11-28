using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Cảnh báo truy cập bất thường, đăng nhập thất bại và chặn IP. Chỉ Admin được vào.
[Area("Admin")]
[Authorize(Roles = SD.Role_Admin)]
public class BaoMatController : Controller
{
    private readonly IBaoMatService _baoMatService;

    public BaoMatController(IBaoMatService baoMatService)
    {
        _baoMatService = baoMatService;
    }

    private string IpCuaBan => ChuanHoaIp.Chuoi(HttpContext.Connection.RemoteIpAddress);

    // GET: /Admin/BaoMat/CanhBao?soGio=24|168|720
    public async Task<IActionResult> CanhBao(int soGio = 24)
    {
        return View(await _baoMatService.GetCanhBaoAsync(soGio));
    }

    // GET: /Admin/BaoMat/DangNhapThatBai?soGio=24|168|720&ip=...&soLanToiThieu=5
    public async Task<IActionResult> DangNhapThatBai(int soGio = 24, string? ip = null,
        int soLanToiThieu = DangNhapThatBaiTrangVM.SoLanToiThieuMacDinh)
    {
        return View(await _baoMatService.GetDangNhapThatBaiAsync(soGio, ip, soLanToiThieu));
    }

    // GET: /Admin/BaoMat/IpBiChan?ip=... - danh sách IP bị chặn; ip điền sẵn vào form chặn
    public async Task<IActionResult> IpBiChan(string? ip = null)
    {
        return View(await _baoMatService.GetIpBiChanAsync(ip, IpCuaBan));
    }

    // POST: /Admin/BaoMat/Chan
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Chan(string? ip, string? lyDo, int soGio)
    {
        var (thanhCong, thongBao) = await _baoMatService.ChanIpAsync(ip, lyDo, soGio,
            User.Identity?.Name ?? "", IpCuaBan);
        TempData[thanhCong ? "success" : "error"] = thongBao;
        // Lỗi thì giữ lại IP trong form để sửa
        return RedirectToAction(nameof(IpBiChan), new { ip = thanhCong ? null : ip });
    }

    // POST: /Admin/BaoMat/GoChan/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GoChan(int id)
    {
        var (thanhCong, thongBao) = await _baoMatService.GoChanIpAsync(id);
        TempData[thanhCong ? "success" : "error"] = thongBao;
        return RedirectToAction(nameof(IpBiChan));
    }
}
