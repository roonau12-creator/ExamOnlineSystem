using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Kỳ thi gồm nhiều ca thi. Xem: quyền xem mọi lịch thi; sửa: quyền quản lý lịch thi, và là người tạo
// hoặc người được sửa lịch của mọi giảng viên
[Area("Admin")]
[Authorize(Policy = Quyen.LichThiXemTatCa)]
public class KyThiController : Controller
{
    private readonly IKyThiService _kyThiService;
    private readonly ILichThiService _lichThiService;
    private readonly IDeThiService _deThiService;
    private readonly IDanhMucCauHoiService _danhMucService;
    private readonly UserManager<ApplicationUser> _userManager;

    public KyThiController(IKyThiService kyThiService, ILichThiService lichThiService, IDeThiService deThiService,
        IDanhMucCauHoiService danhMucService, UserManager<ApplicationUser> userManager)
    {
        _kyThiService = kyThiService;
        _lichThiService = lichThiService;
        _deThiService = deThiService;
        _danhMucService = danhMucService;
        _userManager = userManager;
    }

    // GET: /Admin/KyThi
    public async Task<IActionResult> Index() => View(await _kyThiService.GetAllAsync());

    // GET: /Admin/KyThi/Details/5 - thông tin chung và các ca thi
    public async Task<IActionResult> Details(int id)
    {
        var kyThi = await _kyThiService.GetByIdAsync(id);
        if (kyThi == null)
        {
            return NotFound();
        }

        ViewData["CaThi"] = await CacCaAsync(id);
        ViewData["DuocSua"] = DuocSua(kyThi);
        return View(kyThi);
    }

    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> Create()
    {
        await NapMonHocAsync();
        return View(new KyThiFormVM());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> Create(KyThiFormVM vm)
    {
        await KiemTraMonHocAsync(vm.MonHocId);
        if (!ModelState.IsValid)
        {
            await NapMonHocAsync();
            return View(vm);
        }

        var kyThi = TaoTuForm(vm);
        kyThi.NguoiTaoId = _userManager.GetUserId(User);
        await _kyThiService.CreateAsync(kyThi);
        TempData["success"] = $"Đã tạo kỳ thi \"{kyThi.TenKyThi}\". Hãy thêm ca thi cho kỳ thi này.";
        return RedirectToAction(nameof(Details), new { id = kyThi.Id });
    }

    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> Edit(int id)
    {
        var kyThi = await _kyThiService.GetByIdAsync(id);
        if (kyThi == null)
        {
            return NotFound();
        }
        if (!DuocSua(kyThi))
        {
            return TuChoi(id);
        }

        var vm = new KyThiFormVM
        {
            Id = kyThi.Id,
            TenKyThi = kyThi.TenKyThi,
            MonHocId = kyThi.MonHocId,
            MoTa = kyThi.MoTa
        };
        vm.NapTu(kyThi);
        await NapMonHocAsync();
        ViewData["SoCaThi"] = await _kyThiService.DemCaThiAsync(id);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> Edit([FromRoute] int id, KyThiFormVM vm)
    {
        var cu = id == vm.Id ? await _kyThiService.GetByIdAsync(id) : null;
        if (cu == null)
        {
            return NotFound();
        }
        if (!DuocSua(cu))
        {
            return TuChoi(id);
        }

        var cacCa = await CacCaAsync(id);
        // Đã có ca thi thì môn giữ nguyên (đề của các ca thuộc môn đó)
        if (cacCa.Count > 0)
        {
            vm.MonHocId = cu.MonHocId;
            ModelState.Remove(nameof(vm.MonHocId));
        }
        else
        {
            await KiemTraMonHocAsync(vm.MonHocId);
        }
        if (ModelState.IsValid)
        {
            await KiemTraCaChuaThiAsync(vm, cacCa);
        }
        if (!ModelState.IsValid)
        {
            await NapMonHocAsync();
            ViewData["SoCaThi"] = cacCa.Count;
            return View(vm);
        }

        var kyThi = TaoTuForm(vm);
        var (capNhat, giuNguyen) = await _kyThiService.UpdateAsync(kyThi);
        TempData["success"] = $"Đã cập nhật kỳ thi \"{kyThi.TenKyThi}\". Quy tắc áp dụng cho {capNhat} ca chưa diễn ra" +
                              (giuNguyen > 0 ? $"; {giuNguyen} ca đang hoặc đã diễn ra giữ nguyên." : ".");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> Delete(int id)
    {
        var kyThi = await _kyThiService.GetByIdAsync(id);
        if (kyThi == null)
        {
            return NotFound();
        }
        if (!DuocSua(kyThi))
        {
            return TuChoi(id);
        }

        var (success, message) = await _kyThiService.DeleteAsync(id);
        TempData[success ? "success" : "error"] = message;
        return success ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    private bool DuocSua(KyThi kyThi) =>
        User.CoQuyen(Quyen.LichThiQuanLy) &&
        (User.QuanLyMoiDeThi() || kyThi.NguoiTaoId == _userManager.GetUserId(User));

    private IActionResult TuChoi(int id)
    {
        TempData["error"] = "Bạn chỉ được sửa kỳ thi do mình tạo";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<List<LichThiListItemVM>> CacCaAsync(int kyThiId) =>
        (await _lichThiService.GetAllLichThiAsync()).Where(l => l.KyThiId == kyThiId).ToList();

    // Quy tắc mới phải dùng được cho mọi ca chưa diễn ra
    private async Task KiemTraCaChuaThiAsync(KyThiFormVM vm, List<LichThiListItemVM> cacCa)
    {
        var cacDe = (await _deThiService.GetAllDeThiAsync()).ToDictionary(d => d.Id);
        foreach (var ca in cacCa.Where(c => c.ThoiGianBatDau > DateTime.UtcNow))
        {
            if (!cacDe.TryGetValue(ca.DeThiId, out var de))
            {
                continue;
            }
            var thoiLuong = vm.ThoiLuongRieng ?? de.ThoiLuong;
            var khung = (ca.ThoiGianKetThuc - ca.ThoiGianBatDau).TotalMinutes;
            if (khung < thoiLuong)
            {
                ModelState.AddModelError(nameof(vm.ThoiLuongRieng),
                    $"Ca \"{ca.TenLichThi}\" chỉ mở {khung:0} phút, ngắn hơn thời gian làm bài {thoiLuong} phút");
            }
            if (vm.SoCauRieng > de.SoCauHoi)
            {
                ModelState.AddModelError(nameof(vm.SoCauRieng),
                    $"Đề {de.MaDeThi} của ca \"{ca.TenLichThi}\" chỉ có {de.SoCauHoi} câu");
            }
        }
    }

    private static KyThi TaoTuForm(KyThiFormVM vm)
    {
        var kyThi = new KyThi
        {
            Id = vm.Id,
            TenKyThi = vm.TenKyThi.Trim(),
            MonHocId = vm.MonHocId,
            MoTa = string.IsNullOrWhiteSpace(vm.MoTa) ? null : vm.MoTa.Trim()
        };
        vm.GanVao(kyThi);
        return kyThi;
    }

    private async Task KiemTraMonHocAsync(int monHocId)
    {
        if (monHocId > 0 && (await _danhMucService.GetAllMonHocAsync()).All(m => m.Id != monHocId))
        {
            ModelState.AddModelError(nameof(KyThiFormVM.MonHocId), "Môn học không tồn tại");
        }
    }

    private async Task NapMonHocAsync()
    {
        ViewData["MonHocList"] = new SelectList(await _danhMucService.GetAllMonHocAsync(),
            nameof(MonHoc.Id), nameof(MonHoc.TenMonHoc));
    }
}
