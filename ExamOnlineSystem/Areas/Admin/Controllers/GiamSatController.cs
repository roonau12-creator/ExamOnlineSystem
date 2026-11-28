using ExamOnlineSystem.Areas.Admin.Models;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Middlewares;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Giám sát thi: theo dõi thí sinh đang thi, nhật ký, ảnh webcam và thao tác của giám thị
[Area("Admin")]
[Authorize(Policy = Quyen.KetQuaTheoDoi)]
public class GiamSatController : Controller
{
    private readonly IGiamSatService _giamSatService;
    private readonly ILamBaiService _lamBaiService;
    private readonly ILichThiService _lichThiService;
    private readonly IChamThiService _chamThiService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AnhGiamSatStorage _anhStorage;

    public GiamSatController(IGiamSatService giamSatService, ILamBaiService lamBaiService,
        ILichThiService lichThiService, IChamThiService chamThiService, UserManager<ApplicationUser> userManager,
        AnhGiamSatStorage anhStorage)
    {
        _giamSatService = giamSatService;
        _lamBaiService = lamBaiService;
        _lichThiService = lichThiService;
        _chamThiService = chamThiService;
        _userManager = userManager;
        _anhStorage = anhStorage;
    }

    // GET: /Admin/GiamSat – các lịch đang / sắp thi và vừa kết thúc
    public async Task<IActionResult> Index()
    {
        return View(await _giamSatService.GetLichGiamSatAsync(await _lichThiService.LichThiDuocXemAsync(User)));
    }

    // GET: /Admin/GiamSat/Lich/5
    public async Task<IActionResult> Lich(int id)
    {
        var lich = await _lichThiService.GetLichThiByIdAsync(id);
        if (lich == null)
        {
            return NotFound();
        }
        if (!await _lichThiService.DuocXemLichThiAsync(User, id))
        {
            return Forbid();
        }
        var phamVi = await PhamViAsync(id);
        return View(new GiamSatLichVM
        {
            LichThi = lich,
            Phongs = (await _lichThiService.PhongCuaLichAsync(id)).Select(p => (p.Id, p.MaPhong)).ToList(),
            PhamVi = phamVi,
            QuanLy = phamVi.Duoc && phamVi.PhongThiId == null
        });
    }

    // GET: /Admin/GiamSat/DuLieu/5 – dữ liệu tự làm mới của trang theo dõi
    [KhongDemRequest]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> DuLieu(int id)
    {
        if (!await _lichThiService.DuocXemLichThiAsync(User, id))
        {
            return Forbid();
        }
        var phamVi = await PhamViAsync(id);
        var vm = await _giamSatService.GetTheoDoiAsync(id);
        foreach (var ts in vm.ThiSinhs)
        {
            ts.DuocThaoTac = phamVi.DuocVoi(ts.PhongThiId);
            if (!ts.DuocThaoTac)
            {
                // Người chỉ được xem: không gửi địa chỉ IP, lịch sử đăng nhập, ảnh
                ts.DangNhapLuc = null;
                ts.TinHieuCachGiay = null;
                ts.Ip = ts.TrinhDuyet = ts.LyDoDinhChi = null;
                ts.AnhId = null;
            }
        }
        vm.SuKiens = vm.SuKiens.Where(s => phamVi.DuocVoi(s.PhongThiId)).Take(30).ToList();
        return Json(vm);
    }

    // GET: /Admin/GiamSat/ThiSinh/12?lanThiId=30 (id = sinh viên dự thi) – nhật ký, ảnh, đăng nhập
    public async Task<IActionResult> ThiSinh(int id, int? lanThiId)
    {
        var vm = await _giamSatService.GetThiSinhAsync(id, lanThiId);
        if (vm == null)
        {
            return NotFound();
        }
        if (!(await PhamViAsync(vm.LichThiId)).DuocVoi(vm.PhongThiId))
        {
            return Forbid();
        }
        return View(vm);
    }

    // GET: /Admin/GiamSat/Anh/7
    [KhongDemRequest]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> Anh(int id)
    {
        var anh = await _giamSatService.GetAnhAsync(id);
        if (anh == null)
        {
            return NotFound();
        }
        var viTri = await _giamSatService.GetViTriAsync(anh.Value.LanThiId);
        if (viTri == null || !(await PhamViAsync(viTri.Value.LichThiId)).DuocVoi(viTri.Value.PhongThiId))
        {
            return Forbid();
        }
        var duongDan = _anhStorage.DuongDan(anh.Value.LanThiId, anh.Value.TenFile);
        return duongDan != null && System.IO.File.Exists(duongDan)
            ? PhysicalFile(duongDan, "image/jpeg")
            : NotFound();
    }

    // ===== Thao tác trên một lượt thi (trả JSON cho trang theo dõi và trang nhật ký) =====

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> CanhBao(int lanThiId, string? noiDung) =>
        ThaoTacAsync(lanThiId, nguoi => _lamBaiService.CanhBaoAsync(lanThiId, noiDung, nguoi));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DinhChi(int lanThiId, string? lyDo) =>
        ThaoTacAsync(lanThiId, nguoi => _lamBaiService.DinhChiAsync(lanThiId, lyDo, nguoi));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> ChoThiTiep(int lanThiId, int phut, string? lyDo) =>
        ThaoTacAsync(lanThiId, nguoi => _lamBaiService.ChoThiTiepAsync(lanThiId, phut, lyDo, nguoi));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> CongGio(int lanThiId, int phut, string? lyDo) =>
        ThaoTacAsync(lanThiId, nguoi => _lamBaiService.CongGioAsync(lanThiId, phut, lyDo, nguoi));

    // POST: /Admin/GiamSat/XoaAnh/5 – xóa mọi ảnh webcam của lịch thi (người phụ trách, không phải giám thị phòng)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaAnh(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        if (!User.QuanLyMoiDeThi() && !await _chamThiService.LaGiangVienPhuTrachAsync(id, userId))
        {
            return Forbid();
        }
        var daXoa = await _giamSatService.XoaAnhAsync(id);
        foreach (var (lanThiId, tenFile) in daXoa)
        {
            _anhStorage.Xoa(lanThiId, tenFile);
        }
        TempData["success"] = $"Đã xóa {daXoa.Count} ảnh webcam";
        return RedirectToAction(nameof(Lich), new { id });
    }

    private Task<PhamViGiamSat> PhamViAsync(int lichThiId) =>
        _giamSatService.PhamViGiamSatAsync(_chamThiService, User, lichThiId);

    private async Task<IActionResult> ThaoTacAsync(int lanThiId,
        Func<string, Task<(bool Success, string Message)>> thaoTac)
    {
        var viTri = await _giamSatService.GetViTriAsync(lanThiId);
        if (viTri == null)
        {
            return Json(new { success = false, message = "Không tìm thấy lượt thi" });
        }
        if (!(await PhamViAsync(viTri.Value.LichThiId)).DuocVoi(viTri.Value.PhongThiId))
        {
            return Json(new { success = false, message = "Bạn không được phân công coi thí sinh này" });
        }
        var user = await _userManager.GetUserAsync(User);
        var (success, message) = await thaoTac(string.IsNullOrWhiteSpace(user?.HoTen) ? user?.Email ?? "" : user.HoTen);
        return Json(new { success, message });
    }
}
