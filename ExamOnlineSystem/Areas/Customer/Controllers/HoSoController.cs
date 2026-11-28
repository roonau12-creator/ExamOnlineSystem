using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Customer.Controllers;

// Hồ sơ cá nhân của sinh viên đang đăng nhập (không nhận id từ URL).
// Sinh viên chỉ sửa được số điện thoại, địa chỉ và ảnh đại diện; mã SV, họ tên, khoa, lớp do nhà trường quản lý.
[Area("Customer")]
[Authorize(Policy = Quyen.DuThi)]
public class HoSoController : SinhVienControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AnhDaiDienStorage _anhDaiDien;

    public HoSoController(ISinhVienService sinhVienService, UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager, AnhDaiDienStorage anhDaiDien) : base(sinhVienService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _anhDaiDien = anhDaiDien;
    }

    // GET: /Customer/HoSo
    public async Task<IActionResult> Index()
    {
        var vm = await TaoViewModelAsync();
        return vm == null ? KhongCoHoSo() : View(vm);
    }

    // GET: /Customer/HoSo/Edit
    public async Task<IActionResult> Edit()
    {
        var sv = await LaySinhVienAsync();
        if (sv == null)
        {
            return KhongCoHoSo();
        }
        return View(new ChinhSuaHoSoVM
        {
            SinhVien = sv,
            LienHe = new CapNhatLienHeVM { SoDienThoai = sv.SoDienThoai, DiaChi = sv.DiaChi }
        });
    }

    // POST: /Customer/HoSo/Edit – chỉ nhận các trường sinh viên được sửa (Bind theo tiền tố LienHe)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind(Prefix = nameof(ChinhSuaHoSoVM.LienHe))] CapNhatLienHeVM lienHe)
    {
        var sv = await LaySinhVienAsync();
        if (sv == null)
        {
            return KhongCoHoSo();
        }
        if (!ModelState.IsValid)
        {
            return View(new ChinhSuaHoSoVM { SinhVien = sv, LienHe = lienHe });
        }

        await SinhVienService.CapNhatLienHeAsync(sv.Id, lienHe.SoDienThoai, lienHe.DiaChi);
        TempData["success"] = "Đã cập nhật hồ sơ";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Customer/HoSo/DoiAnh – tải ảnh đại diện mới (JPG / PNG / WEBP, tối đa 2 MB)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(AnhDaiDienStorage.KichThuocToiDa + 64 * 1024)]
    public async Task<IActionResult> DoiAnh(IFormFile? anh)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return KhongCoHoSo();
        }

        var (tenFile, loi) = await _anhDaiDien.LuuAsync(anh);
        if (tenFile == null)
        {
            TempData["error"] = loi;
            return RedirectToAction(nameof(Index));
        }
        var (success, anhCu) = await SinhVienService.CapNhatAnhDaiDienAsync(sinhVienId.Value, tenFile);
        if (!success)
        {
            _anhDaiDien.Xoa(tenFile);
            return NotFound();
        }
        _anhDaiDien.Xoa(anhCu);
        TempData["success"] = "Đã cập nhật ảnh đại diện";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Customer/HoSo/XoaAnh – bỏ ảnh đại diện (dùng lại chữ cái đầu)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaAnh()
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return KhongCoHoSo();
        }
        var (_, anhCu) = await SinhVienService.CapNhatAnhDaiDienAsync(sinhVienId.Value, null);
        _anhDaiDien.Xoa(anhCu);
        TempData["success"] = "Đã xóa ảnh đại diện";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Customer/HoSo/AnhDaiDien – ảnh đại diện của chính mình (lưu ngoài wwwroot)
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> AnhDaiDien()
    {
        var sv = await LaySinhVienAsync();
        var duongDan = _anhDaiDien.DuongDan(sv?.AnhDaiDien);
        if (duongDan == null || !System.IO.File.Exists(duongDan))
        {
            return NotFound();
        }
        return PhysicalFile(duongDan, AnhDaiDienStorage.ContentType(sv!.AnhDaiDien!));
    }

    // GET: /Customer/HoSo/ChangePassword
    public IActionResult ChangePassword() => View(new DoiMatKhauVM());

    // POST: /Customer/HoSo/ChangePassword
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(DoiMatKhauVM vm)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        if (ModelState.IsValid)
        {
            var result = await _userManager.ChangePasswordAsync(user, vm.MatKhauHienTai, vm.MatKhauMoi);
            if (result.Succeeded)
            {
                // Đổi mật khẩu làm mới security stamp -> đăng nhập lại để không bị đăng xuất ở phiên hiện tại
                await _signInManager.RefreshSignInAsync(user);
                TempData["success"] = "Đã đổi mật khẩu";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                var truong = error.Code == "PasswordMismatch" ? nameof(DoiMatKhauVM.MatKhauHienTai) : nameof(DoiMatKhauVM.MatKhauMoi);
                ModelState.AddModelError(truong, LoiMatKhau.Dich(error));
            }
        }
        return View(new DoiMatKhauVM()); // không trả lại mật khẩu về form
    }

    private async Task<SinhVien?> LaySinhVienAsync()
    {
        var sinhVienId = await LaySinhVienIdAsync();
        return sinhVienId == null ? null : await SinhVienService.GetSinhVienByIdAsync(sinhVienId.Value);
    }

    private async Task<HoSoSinhVienVM?> TaoViewModelAsync()
    {
        var sinhVien = await LaySinhVienAsync();
        if (sinhVien == null)
        {
            return null;
        }

        var user = await _userManager.GetUserAsync(User);
        return new HoSoSinhVienVM
        {
            SinhVien = sinhVien,
            NgayTaoTaiKhoan = user?.NgayTao,
            LanDangNhapCuoi = user?.LanDangNhapCuoi,
            LienHe = new CapNhatLienHeVM { SoDienThoai = sinhVien.SoDienThoai, DiaChi = sinhVien.DiaChi }
        };
    }
}
