using System.Security.Claims;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Middlewares;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace ExamOnlineSystem.Areas.Customer.Controllers;

// Làm bài thi trực tuyến của sinh viên đang đăng nhập.
// Mọi action đều làm việc trên lượt thi của chính sinh viên đó (không nhận sinhVienId từ URL).
[Area("Customer")]
[Authorize(Policy = Quyen.DuThi)]
public class LamBaiController : Controller
{
    private readonly ISinhVienService _sinhVienService;
    private readonly ILamBaiService _lamBaiService;
    private readonly HinhAnhCauHoiStorage _hinhAnh;
    private readonly IMemoryCache _cache;
    private readonly IGiamSatService _giamSatService;
    private readonly AnhGiamSatStorage _anhGiamSat;

    // Chống dò mật khẩu vào thi: sai quá số lần này thì phải chờ
    private const int SoLanSaiMatKhauToiDa = 5;
    private static readonly TimeSpan ThoiGianCho = TimeSpan.FromMinutes(5);

    public LamBaiController(ISinhVienService sinhVienService, ILamBaiService lamBaiService,
        HinhAnhCauHoiStorage hinhAnh, IMemoryCache cache, IGiamSatService giamSatService, AnhGiamSatStorage anhGiamSat)
    {
        _giamSatService = giamSatService;
        _anhGiamSat = anhGiamSat;
        _cache = cache;
        _sinhVienService = sinhVienService;
        _lamBaiService = lamBaiService;
        _hinhAnh = hinhAnh;
    }

    // POST: /Customer/LamBai/BatDau/5 (id = Id lịch thi) – mở lượt làm bài rồi vào trang làm bài
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BatDau(int id, string? matKhau, bool dongY, bool dongYCamera)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return View("~/Areas/Customer/Views/HoSo/KhongCoHoSo.cshtml");
        }

        var khoaSai = $"mat-khau-thi:{sinhVienId}:{id}";
        var soLanSai = _cache.Get<int>(khoaSai);
        if (soLanSai >= SoLanSaiMatKhauToiDa)
        {
            TempData["error"] = "Bạn đã nhập sai mật khẩu quá nhiều lần. Hãy thử lại sau 5 phút";
            return RedirectToAction("XacNhan", "LichThi", new { id });
        }

        var (success, message, lanThiId, saiMatKhau) =
            await _lamBaiService.BatDauAsync(sinhVienId.Value, id, matKhau, dongY, dongYCamera);
        if (saiMatKhau)
        {
            _cache.Set(khoaSai, soLanSai + 1, ThoiGianCho);
        }
        if (!success)
        {
            TempData["error"] = message;
            return RedirectToAction("XacNhan", "LichThi", new { id });
        }
        return RedirectToAction(nameof(Index), new { id = lanThiId });
    }

    // GET: /Customer/LamBai/Index/7 (id = Id lần thi) – giao diện làm bài
    public async Task<IActionResult> Index(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return View("~/Areas/Customer/Views/HoSo/KhongCoHoSo.cshtml");
        }

        var vm = await _lamBaiService.GetBaiLamAsync(sinhVienId.Value, id.Value);
        if (vm == null)
        {
            return NotFound(); // lần thi không tồn tại hoặc không phải của sinh viên này
        }
        if (vm.TrangThai != 0)
        {
            return RedirectToAction(nameof(KetQua), new { id = vm.LanThiId }); // đã nộp
        }
        await _giamSatService.GhiMoTrangAsync(sinhVienId.Value, vm.LanThiId, DiaChiIp(), TrinhDuyet());
        return View(vm);
    }

    // ===== Giám sát (trang làm bài gọi bằng AJAX) =====

    // POST: /Customer/LamBai/TinHieu/7 – tín hiệu định kỳ; trả về giờ còn lại, trạng thái bài và lời nhắc
    [HttpPost]
    [ValidateAntiForgeryToken]
    [KhongDemRequest]
    public async Task<IActionResult> TinHieu(int id, TinHieuGuiLenVM guiLen)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        return Json(sinhVienId == null
            ? new TinHieuVM()
            : await _giamSatService.NhanTinHieuAsync(sinhVienId.Value, id, guiLen, DiaChiIp(), TrinhDuyet()));
    }

    // POST: /Customer/LamBai/SuKien/7 – trình duyệt phát hiện sự kiện bất thường
    [HttpPost]
    [ValidateAntiForgeryToken]
    [KhongDemRequest]
    public async Task<IActionResult> SuKien(int id, string? ma)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        return Json(new
        {
            success = sinhVienId != null && await _giamSatService.GhiSuKienAsync(sinhVienId.Value, id, ma)
        });
    }

    // POST: /Customer/LamBai/AnhGiamSat/7 – ảnh webcam (chỉ khi kỳ thi bật giám sát webcam)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [KhongDemRequest]
    [RequestSizeLimit(QuyTacGiamSat.KichThuocAnhToiDa + 8 * 1024)]
    public async Task<IActionResult> AnhGiamSat(int id, IFormFile? anh, LyDoChupAnh lyDo)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null || !await _giamSatService.DuocNhanAnhAsync(sinhVienId.Value, id))
        {
            return Json(new { success = false });
        }
        var tenFile = await _anhGiamSat.LuuAsync(id, anh);
        if (tenFile == null)
        {
            return Json(new { success = false, message = "Ảnh không hợp lệ" });
        }
        await _giamSatService.LuuAnhAsync(id, tenFile, lyDo);
        return Json(new { success = true });
    }

    // POST: /Customer/LamBai/LuuCau – lưu bài làm của một câu (gọi bằng AJAX khi sinh viên chọn / nhập)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuCau(int lanThiId, int cauHoiLanThiId, List<int>? dapAnIds, string? noiDungTraLoi)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return Json(new { success = false, message = "Tài khoản của bạn chưa gắn hồ sơ sinh viên" });
        }

        var (success, message, soCauDaLam) = await _lamBaiService.LuuCauAsync(sinhVienId.Value, lanThiId,
            cauHoiLanThiId, dapAnIds ?? new List<int>(), noiDungTraLoi);
        return Json(new { success, message, soCauDaLam });
    }

    // POST: /Customer/LamBai/NopBai/7 (id = Id lần thi); tuDong = true khi hết giờ
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NopBai(int id, bool tuDong = false)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return View("~/Areas/Customer/Views/HoSo/KhongCoHoSo.cshtml");
        }

        var (success, message) = await _lamBaiService.NopBaiAsync(sinhVienId.Value, id, tuDong);
        if (!success)
        {
            TempData["error"] = message;
            return RedirectToAction(nameof(Index), new { id });
        }

        TempData["success"] = message;
        return RedirectToAction(nameof(KetQua), new { id });
    }

    // POST: /Customer/LamBai/ViPham/7 – trang làm bài báo sinh viên mở / chuyển sang tab khác (AJAX)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ViPham(int id)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return Json(new { success = false, message = "Tài khoản của bạn chưa gắn hồ sơ sinh viên" });
        }

        var (success, message, dinhChi, conLai) = await _lamBaiService.GhiNhanRoiTabAsync(sinhVienId.Value, id);
        return Json(new { success, message, dinhChi, conLai });
    }

    // GET: /Customer/LamBai/KetQua/7 – kết quả ngay sau khi nộp bài
    public async Task<IActionResult> KetQua(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return View("~/Areas/Customer/Views/HoSo/KhongCoHoSo.cshtml");
        }

        var vm = await _lamBaiService.GetKetQuaAsync(sinhVienId.Value, id.Value);
        if (vm == null)
        {
            // Chưa nộp thì về lại trang làm bài
            return RedirectToAction(nameof(Index), new { id });
        }
        return View(vm);
    }

    // GET: /Customer/LamBai/HinhAnh/12 (id = Id câu hỏi trong lần thi) – ảnh minh họa của câu hỏi
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> HinhAnh(int id)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return NotFound();
        }

        var tenFile = await _lamBaiService.GetTenFileHinhAnhAsync(sinhVienId.Value, id);
        var duongDan = _hinhAnh.DuongDan(tenFile);
        if (duongDan == null || !System.IO.File.Exists(duongDan))
        {
            return NotFound();
        }
        return PhysicalFile(duongDan, HinhAnhCauHoiStorage.ContentType(tenFile!));
    }

    private string DiaChiIp()
    {
        var ip = HttpContext.Connection.RemoteIpAddress;
        return (ip is { IsIPv4MappedToIPv6: true } ? ip.MapToIPv4() : ip)?.ToString() ?? "";
    }

    private string TrinhDuyet()
    {
        var t = PhanTichUserAgent.PhanTich(Request.Headers.UserAgent.ToString());
        return $"{t.TrinhDuyet} trên {t.HeDieuHanh}, {t.ThietBi}";
    }

    private async Task<int?> LaySinhVienIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId == null ? null : await _sinhVienService.GetSinhVienIdByUserIdAsync(userId);
    }
}
