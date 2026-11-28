using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Quản lý kết quả: theo dõi tiến độ làm bài và kết quả thi của từng lịch thi
[Area("Admin")]
[Authorize(Policy = Quyen.KetQuaTheoDoi)]
public partial class KetQuaThiController : Controller
{
    private readonly IKetQuaThiService _ketQuaThiService;

    private readonly ILichThiService _lichThiService;
    private readonly IChamThiService _chamThiService;
    private readonly IDanhMucCauHoiService _danhMucCauHoiService;
    private readonly UserManager<ApplicationUser> _userManager;

    public KetQuaThiController(IKetQuaThiService ketQuaThiService, ILichThiService lichThiService,
        IChamThiService chamThiService, UserManager<ApplicationUser> userManager,
        IDanhMucCauHoiService danhMucCauHoiService)
    {
        _danhMucCauHoiService = danhMucCauHoiService;
        _chamThiService = chamThiService;
        _userManager = userManager;
        _ketQuaThiService = ketQuaThiService;
        _lichThiService = lichThiService;
    }

    // GET: /Admin/KetQuaThi
    public IActionResult Index()
    {
        return View();
    }

    // GET: /Admin/KetQuaThi/Details/5 - Theo dõi kết quả của một lịch thi
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }
        var vm = await _ketQuaThiService.GetKetQuaByLichThiAsync(id.Value);
        if (vm == null)
        {
            return NotFound();
        }
        if (!await _lichThiService.DuocXemLichThiAsync(User, id.Value))
        {
            return Forbid();
        }
        ViewData["ChamThi"] = await _chamThiService.GetLichAsync(id.Value);
        ViewData["DuocXacNhan"] = await _chamThiService.DuocXacNhanAsync(User, id.Value);
        ViewData["DuocCham"] = await _chamThiService.DuocChamAsync(User, id.Value);
        return View(vm);
    }

    // POST: /Admin/KetQuaThi/XacNhan/5 - khóa điểm và công bố cho sinh viên
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.KetQuaXacNhan)]
    public async Task<IActionResult> XacNhan(int id)
    {
        if (!await _chamThiService.DuocXacNhanAsync(User, id))
        {
            return Forbid();
        }
        var user = await _userManager.GetUserAsync(User);
        var (success, message) = await _chamThiService.XacNhanAsync(id,
            string.IsNullOrWhiteSpace(user?.HoTen) ? user?.Email ?? "" : user.HoTen);
        TempData[success ? "success" : "error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Hủy xác nhận làm sinh viên không còn thấy điểm nên chỉ người quản lý mọi lịch thi được làm
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.KetQuaXacNhan)]
    public async Task<IActionResult> HuyXacNhan(int id)
    {
        if (!User.QuanLyMoiDeThi())
        {
            return Forbid();
        }
        var (success, message) = await _chamThiService.HuyXacNhanAsync(id);
        TempData[success ? "success" : "error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/KetQuaThi/BaiLam/5 - Bài làm chi tiết của một lần thi
    [Authorize(Policy = Quyen.KetQuaBaiLam)]
    public async Task<IActionResult> BaiLam(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }
        var vm = await _ketQuaThiService.GetBaiThiAsync(id.Value);
        if (vm == null)
        {
            return NotFound();
        }
        if (!await _lichThiService.DuocXemLichThiAsync(User, vm.LichThiId))
        {
            return Forbid();
        }
        return View(vm);
    }

    #region API CALLS

    // Dữ liệu cho bảng danh sách (DataTables)
    public async Task<IActionResult> GetAllKetQua()
    {
        var bayGio = DateTime.UtcNow;
        var duocXem = await _lichThiService.LichThiDuocXemAsync(User);
        var ds = (await _ketQuaThiService.GetTongHopKetQuaAsync())
            .Where(l => duocXem == null || duocXem.Contains(l.Id));
        var data = ds.Select(l => new
        {
            l.Id,
            l.TenLichThi,
            l.DeThiId,
            l.MaDeThi,
            l.TenDeThi,
            l.TenMonHoc,
            l.TongDiem,
            BatDau = l.ThoiGianBatDau.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
            KetThuc = l.ThoiGianKetThuc.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
            BatDauSort = l.ThoiGianBatDau.ToString("yyyyMMddHHmm"),
            CungNgay = l.ThoiGianBatDau.ToLocalTime().Date == l.ThoiGianKetThuc.ToLocalTime().Date,
            l.TenGiaoVien,
            Lops = string.Join(", ", l.Lops),
            l.SoSinhVien,
            l.SoChuaThi,
            l.SoDangThi,
            l.SoDaNop,
            l.SoCoDiem,
            l.SoChuaCham,
            l.SoDat,
            l.TiLeNop,
            l.TiLeDat,
            DiemTrungBinh = l.DiemTrungBinhHe10,
            DiemCaoNhat = l.DiemCaoNhatHe10,
            DiemThapNhat = l.DiemThapNhatHe10,
            TrangThai = TrangThaiLichThi.Tinh(l.ThoiGianBatDau, l.ThoiGianKetThuc, bayGio, l.TinhTrang)
        });
        return Json(new { data });
    }

    // Dữ liệu làm mới trang Theo dõi khi lịch thi đang diễn ra (không tải lại cả trang)
    public async Task<IActionResult> TheoDoi(int id)
    {
        if (!await _lichThiService.DuocXemLichThiAsync(User, id))
        {
            return Forbid();
        }
        var vm = await _ketQuaThiService.GetKetQuaByLichThiAsync(id);
        if (vm == null)
        {
            return Json(new { success = false, message = "Không tìm thấy lịch thi" });
        }
        return Json(new
        {
            success = true,
            trangThai = vm.TrangThai,
            tongHop = new
            {
                vm.TongHop.SoSinhVien,
                vm.TongHop.SoChuaThi,
                vm.TongHop.SoDangThi,
                vm.TongHop.SoDaNop,
                vm.TongHop.SoCoDiem,
                vm.TongHop.SoChuaCham,
                vm.TongHop.SoDat,
                vm.TongHop.TiLeNop,
                vm.TongHop.TiLeDat,
                DiemTrungBinh = vm.TongHop.DiemTrungBinhHe10,
                DiemCaoNhat = vm.TongHop.DiemCaoNhatHe10,
                DiemThapNhat = vm.TongHop.DiemThapNhatHe10
            },
            phanBo = vm.PhanBo.Select(p => new { p.Nhan, p.XepLoai, p.Mau, p.SoLuong, p.TiLe }),
            sinhViens = vm.SinhViens.Select(s => new
            {
                s.Id,
                s.MaSinhVien,
                s.HoTen,
                s.MaLop,
                s.TenLop,
                s.TrangThai,
                TenTrangThai = KetQuaLabel.TenTrangThai(s.TrangThai),
                MauTrangThai = KetQuaLabel.MauTrangThai(s.TrangThai),
                s.SoLanThi,
                s.LanThiId,
                BatDau = s.ThoiGianBatDau?.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
                NopBai = s.ThoiGianNopBai?.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
                BatDauSort = s.ThoiGianBatDau?.ToString("yyyyMMddHHmm") ?? "",
                NopBaiSort = s.ThoiGianNopBai?.ToString("yyyyMMddHHmm") ?? "",
                s.SoPhutLamBai,
                s.Diem,
                s.DiemHe10,
                s.Dat,
                s.XepLoai,
                MauXepLoai = KetQuaLabel.MauXepLoai(s.XepLoai)
            })
        });
    }

    #endregion
}
