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

// Đơn phúc khảo: giám khảo tiếp nhận và đề xuất, người phụ trách / quản lý phê duyệt.
// Vào được khi có quyền chấm bài hoặc quyền xác nhận kết quả; từng thao tác kiểm tra quyền theo lịch thi
[Area("Admin")]
[Authorize]
public class PhucKhaoController : Controller
{
    private readonly IChamThiService _chamThiService;
    private readonly UserManager<ApplicationUser> _userManager;

    public PhucKhaoController(IChamThiService chamThiService, UserManager<ApplicationUser> userManager)
    {
        _chamThiService = chamThiService;
        _userManager = userManager;
    }

    // GET: /Admin/PhucKhao?trangThai=0&cuaToi=true
    public async Task<IActionResult> Index(int? trangThai, bool cuaToi)
    {
        if (!CoQuyenVao())
        {
            return Forbid();
        }
        // Người quản lý mọi lịch thi thấy tất cả; người khác: lịch mình phụ trách hoặc được phân công chấm
        var phamVi = User.QuanLyMoiDeThi() ? null : await _chamThiService.GetLichDuocChamAsync(UserId);
        var tatCa = await _chamThiService.GetDonPhucKhaoAsync(phamVi);

        // "Cần tôi xử lý": đơn chờ nhận mà tôi chấm được, đơn tôi đang chấm, đơn chờ tôi duyệt
        var canToi = new HashSet<int>();
        foreach (var nhom in tatCa.Where(d => PhucKhao.DangMo(d.TrangThai)).GroupBy(d => d.LichThiId))
        {
            var cham = await _chamThiService.DuocChamAsync(User, nhom.Key);
            var duyet = await _chamThiService.DuocXacNhanAsync(User, nhom.Key);
            canToi.UnionWith(nhom.Where(d =>
                    (d.TrangThai == PhucKhao.ChoXuLy && cham) ||
                    (d.TrangThai == PhucKhao.DaTiepNhan && d.NguoiTiepNhanId == UserId) ||
                    (d.TrangThai == PhucKhao.ChoPheDuyet && duyet && d.NguoiTiepNhanId != UserId))
                .Select(d => d.Id));
        }

        ViewData["TrangThai"] = trangThai;
        ViewData["CuaToi"] = cuaToi;
        ViewData["CanToi"] = canToi;
        ViewData["Dem"] = tatCa.GroupBy(d => d.TrangThai).ToDictionary(g => g.Key, g => g.Count());
        return View(tatCa
            .Where(d => (trangThai == null || d.TrangThai == trangThai) && (!cuaToi || canToi.Contains(d.Id)))
            // Đơn còn mở lên trước (cũ trước), đơn đã xong xếp sau (mới trước)
            .OrderBy(d => !PhucKhao.DangMo(d.TrangThai))
            .ThenBy(d => PhucKhao.DangMo(d.TrangThai) ? d.NgayGui.Ticks : -d.NgayGui.Ticks)
            .ToList());
    }

    // GET: /Admin/PhucKhao/Xem/3
    public async Task<IActionResult> Xem(int id)
    {
        var (tuChoi, quyen) = await KiemTraAsync(id);
        return tuChoi ?? View(await ChiTietAsync(id, quyen));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> TiepNhan(int id) => ThaoTacAsync(id, async (quyen, ten) =>
        quyen.Cham
            ? await _chamThiService.TiepNhanAsync(id, UserId, ten)
            : (false, "Bạn không được phân công chấm lịch thi này"));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> TraDon(int id, string? ghiChu) => ThaoTacAsync(id, (quyen, ten) =>
        _chamThiService.TraDonAsync(id, UserId, ten, quyen.Duyet, ghiChu));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeXuat(int id, bool chapNhan, List<ChamCauVM> cau, string? phanHoi)
    {
        var (tuChoi, quyen) = await KiemTraAsync(id);
        if (tuChoi != null || !quyen.Cham)
        {
            return tuChoi ?? Forbid();
        }
        var (success, message) = await _chamThiService.DeXuatAsync(id, UserId, await TenAsync(), chapNhan, cau, phanHoi);
        if (success)
        {
            TempData["success"] = message;
            return RedirectToAction(nameof(Xem), new { id });
        }
        // Dữ liệu sai: hiện lại trang, giữ những gì đã nhập
        ViewData["Loi"] = message;
        ViewData["Nhap"] = cau.GroupBy(c => c.CauHoiLanThiId).ToDictionary(g => g.Key, g => g.Last());
        ViewData["PhanHoi"] = phanHoi;
        return View(nameof(Xem), await ChiTietAsync(id, quyen));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> PheDuyet(int id) => ThaoTacAsync(id, async (quyen, ten) =>
        quyen.Duyet
            ? await _chamThiService.PheDuyetAsync(id, UserId, ten)
            : (false, "Bạn không có quyền phê duyệt đơn của lịch thi này"));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> TraLai(int id, string? ghiChu) => ThaoTacAsync(id, async (quyen, ten) =>
        quyen.Duyet
            ? await _chamThiService.TraLaiAsync(id, UserId, ten, ghiChu)
            : (false, "Bạn không có quyền phê duyệt đơn của lịch thi này"));

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool CoQuyenVao() => User.CoQuyen(Quyen.KetQuaChamBai) || User.CoQuyen(Quyen.KetQuaXacNhan);

    private async Task<string> TenAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        return string.IsNullOrWhiteSpace(user?.HoTen) ? user?.Email ?? UserId : user.HoTen;
    }

    // Người mở được đơn: chấm được hoặc duyệt được lịch thi của đơn
    private async Task<(IActionResult? TuChoi, (bool Cham, bool Duyet) Quyen)> KiemTraAsync(int id)
    {
        var lichThiId = await _chamThiService.GetLichThiCuaDonAsync(id);
        if (lichThiId == null)
        {
            return (NotFound(), default);
        }
        var cham = await _chamThiService.DuocChamAsync(User, lichThiId.Value);
        var duyet = await _chamThiService.DuocXacNhanAsync(User, lichThiId.Value);
        return cham || duyet ? (null, (cham, duyet)) : (Forbid(), default);
    }

    private async Task<IActionResult> ThaoTacAsync(int id,
        Func<(bool Cham, bool Duyet), string, Task<(bool Success, string Message)>> thaoTac)
    {
        var (tuChoi, quyen) = await KiemTraAsync(id);
        if (tuChoi != null)
        {
            return tuChoi;
        }
        var (success, message) = await thaoTac(quyen, await TenAsync());
        TempData[success ? "success" : "error"] = message;
        return RedirectToAction(nameof(Xem), new { id });
    }

    private async Task<ChiTietPhucKhaoVM> ChiTietAsync(int id, (bool Cham, bool Duyet) quyen)
    {
        var vm = (await _chamThiService.GetDonAsync(id))!;
        var laNguoiNhan = vm.Don.NguoiTiepNhanId == UserId;
        vm.TiepNhanDuoc = vm.Don.TrangThai == PhucKhao.ChoXuLy && quyen.Cham;
        vm.DeXuatDuoc = vm.Don.TrangThai == PhucKhao.DaTiepNhan && laNguoiNhan && quyen.Cham;
        vm.TraDonDuoc = vm.Don.TrangThai == PhucKhao.DaTiepNhan && (laNguoiNhan || quyen.Duyet);
        vm.LaNguoiDeXuat = laNguoiNhan;
        vm.PheDuyetDuoc = vm.Don.TrangThai == PhucKhao.ChoPheDuyet && quyen.Duyet && !laNguoiNhan;
        return vm;
    }
}
