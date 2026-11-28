using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Customer.Controllers;

// Trung tâm thông báo của tài khoản đang đăng nhập. Mọi thao tác đều giới hạn theo userId (không đụng được thông báo người khác).
// Các action POST trả JSON khi gọi bằng AJAX, ngược lại chuyển hướng về trang trước.
[Area("Customer")]
[Authorize(Policy = Quyen.DuThi)]
public class ThongBaoController : SinhVienControllerBase
{
    private readonly IThongBaoService _thongBaoService;

    public ThongBaoController(ISinhVienService sinhVienService, IThongBaoService thongBaoService) : base(sinhVienService)
    {
        _thongBaoService = thongBaoService;
    }

    // GET: /Customer/ThongBao?Loai=&TuKhoa=&ChuaDoc=&Trang=
    public async Task<IActionResult> Index(BoLocThongBao loc)
    {
        if (loc.Loai != null && !LoaiThongBaoHopLe(loc.Loai.Value))
        {
            loc.Loai = null;
        }
        return View(await _thongBaoService.GetTrangAsync(UserId!, loc));
    }

    // POST: /Customer/ThongBao/Open/5 – đánh dấu đã đọc rồi mở trang liên quan
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(int id)
    {
        var (timThay, duongDan) = await _thongBaoService.DanhDauDaDocAsync(UserId!, id);
        if (!timThay)
        {
            return NotFound();
        }
        // Chỉ chuyển trong hệ thống (chặn open redirect)
        return !string.IsNullOrEmpty(duongDan) && Url.IsLocalUrl(duongDan)
            ? LocalRedirect(duongDan)
            : RedirectToAction(nameof(Index));
    }

    // POST: /Customer/ThongBao/MarkAsRead/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var (timThay, _) = await _thongBaoService.DanhDauDaDocAsync(UserId!, id);
        return await KetQuaAsync(timThay, timThay ? null : "Không tìm thấy thông báo");
    }

    // POST: /Customer/ThongBao/MarkAllAsRead
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var soLuong = await _thongBaoService.DanhDauTatCaDaDocAsync(UserId!);
        return await KetQuaAsync(true, soLuong > 0 ? $"Đã đánh dấu {soLuong} thông báo là đã đọc" : "Không có thông báo chưa đọc");
    }

    // POST: /Customer/ThongBao/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var daXoa = await _thongBaoService.XoaAsync(UserId!, id);
        return await KetQuaAsync(daXoa, daXoa ? "Đã xóa thông báo" : "Không tìm thấy thông báo");
    }

    private async Task<IActionResult> KetQuaAsync(bool success, string? message)
    {
        if (LaAjax)
        {
            return Json(new { success, message, soChuaDoc = await _thongBaoService.DemChuaDocAsync(UserId!) });
        }
        if (message != null)
        {
            TempData[success ? "success" : "error"] = message;
        }
        // Quay lại đúng trang / bộ lọc đang xem
        var truoc = Request.Headers.Referer.ToString();
        return Uri.TryCreate(truoc, UriKind.Absolute, out var uri) && uri.Host == Request.Host.Host && Url.IsLocalUrl(uri.PathAndQuery)
            ? LocalRedirect(uri.PathAndQuery)
            : RedirectToAction(nameof(Index));
    }

    private static bool LoaiThongBaoHopLe(int loai) => Array.IndexOf(LoaiThongBao.TatCa, loai) >= 0;
}
