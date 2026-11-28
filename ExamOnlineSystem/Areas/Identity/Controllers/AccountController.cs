using ExamOnlineSystem.Business.Service;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Encodings.Web;

namespace ExamOnlineSystem.Areas.Identity.Controllers;

[Area("Identity")]
public class AccountController : Controller
{
    // Một thông báo chung cho sai email / sai mật khẩu, không để lộ email nào đã có tài khoản
    private const string SaiThongTin = "Email hoặc mật khẩu không đúng";


    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    private readonly NguoiDungOnlineTracker _online;
    private readonly IUserService _userService;
    private readonly IBaoMatService _baoMatService;
    private readonly ILogger<AccountController> _logger;

    // Mỗi tài khoản chỉ được gửi lại email đặt lại mật khẩu sau khoảng này (chống spam hộp thư)
    private static readonly TimeSpan ChoGuiLai = TimeSpan.FromMinutes(2);

    private readonly HangDoiEmail _hangDoiEmail;
    private readonly IMemoryCache _cache;
    private readonly EmailOptions _emailOptions;
    private readonly IWebHostEnvironment _moiTruong;

    public AccountController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager, NguoiDungOnlineTracker online, IUserService userService,
        IBaoMatService baoMatService, ILogger<AccountController> logger, HangDoiEmail hangDoiEmail,
        IMemoryCache cache, IOptionsSnapshot<EmailOptions> emailOptions, IWebHostEnvironment moiTruong)
    {
        _hangDoiEmail = hangDoiEmail;
        _cache = cache;
        _emailOptions = emailOptions.Value;
        _moiTruong = moiTruong;
        _baoMatService = baoMatService;
        _signInManager = signInManager;
        _userManager = userManager;
        _roleManager = roleManager;
        _online = online;
        _userService = userService;
        _logger = logger;
    }

    // GET: /Identity/Account/Login
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // POST: /Identity/Account/Login
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVM model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            await GhiDangNhapThatBaiAsync(model.Email, LyDoDangNhapThatBai.EmailKhongTonTai);
            ModelState.AddModelError(string.Empty, SaiThongTin);
            return View(model);
        }

        if (!user.DangHoatDong)
        {
            await GhiDangNhapThatBaiAsync(model.Email, LyDoDangNhapThatBai.TaiKhoanBiVoHieu);
            ModelState.AddModelError(string.Empty, "Tài khoản đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password,
            isPersistent: model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            user.LanDangNhapCuoi = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);
            await GhiLichSuDangNhapAsync(user.Id);

            TempData["success"] = "Đăng nhập thành công";
            return RedirectToLocal(returnUrl);
        }

        await GhiDangNhapThatBaiAsync(model.Email,
            result.IsLockedOut ? LyDoDangNhapThatBai.TaiKhoanTamKhoa
            : result.IsNotAllowed ? LyDoDangNhapThatBai.ChuaDuocPhep
            : LyDoDangNhapThatBai.SaiMatKhau);

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản tạm thời bị khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau.");
            return View(model);
        }

        if (result.IsNotAllowed)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản chưa được phép đăng nhập");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, SaiThongTin);
        return View(model);
    }

    // GET: /Identity/Account/ForgotPassword
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordVM());

    // POST: /Identity/Account/ForgotPassword
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordVM model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Email không tồn tại hay bị vô hiệu hóa vẫn hiện cùng một trang xác nhận
        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user is { DangHoatDong: true })
        {
            await GuiEmailDatLaiMatKhauAsync(user);
        }

        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }

    [AllowAnonymous]
    public IActionResult ForgotPasswordConfirmation() => View();

    // GET: /Identity/Account/ResetPassword?email=...&code=...  (liên kết trong email)
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ResetPassword(string? email = null, string? code = null)
    {
        var user = string.IsNullOrEmpty(email) ? null : await _userManager.FindByEmailAsync(email);
        var token = GiaiMaToken(code);

        // Báo ngay nếu liên kết hỏng / hết hạn / đã dùng, khỏi để người dùng nhập xong mới biết
        if (user is not { DangHoatDong: true } || token == null
            || !await _userManager.VerifyUserTokenAsync(user, _userManager.Options.Tokens.PasswordResetTokenProvider,
                UserManager<ApplicationUser>.ResetPasswordTokenPurpose, token))
        {
            return View("LienKetKhongHopLe");
        }

        return View(new ResetPasswordVM { Email = email!, Code = code! });
    }

    // POST: /Identity/Account/ResetPassword
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ResetPassword(ResetPasswordVM model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        var token = GiaiMaToken(model.Code);
        if (user is not { DangHoatDong: true } || token == null)
        {
            return View("LienKetKhongHopLe");
        }

        var result = await _userManager.ResetPasswordAsync(user, token, model.MatKhauMoi);
        if (result.Succeeded)
        {
            // Mở khóa tạm do trước đó nhập sai nhiều lần
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);

            TempData["success"] = "Đã đặt lại mật khẩu. Vui lòng đăng nhập bằng mật khẩu mới";
            return RedirectToAction(nameof(Login));
        }

        if (result.Errors.Any(e => e.Code == "InvalidToken"))
        {
            return View("LienKetKhongHopLe");
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(nameof(model.MatKhauMoi), LoiMatKhau.Dich(error));
        }
        return View(model);
    }

    // GET: /Identity/Account/Profile  - hồ sơ của chính người đang đăng nhập (không nhận id từ URL)
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var vm = await _userService.GetHoSoCaNhanAsync(_userManager.GetUserId(User)!);
        return vm == null ? Challenge() : View(vm);
    }

    // POST: /Identity/Account/Profile  - chỉ nhận các trường được tự sửa
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile([Bind(Prefix = nameof(HoSoCaNhanVM.LienHe))] CapNhatLienHeVM lienHe)
    {
        var userId = _userManager.GetUserId(User)!;
        if (ModelState.IsValid)
        {
            var (success, errors) = await _userService.CapNhatSoDienThoaiCaNhanAsync(userId, lienHe.SoDienThoai);
            if (success)
            {
                TempData["success"] = "Đã cập nhật số điện thoại";
                return RedirectToAction(nameof(Profile));
            }

            foreach (var error in errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        var vm = await _userService.GetHoSoCaNhanAsync(userId);
        if (vm == null)
        {
            return Challenge();
        }
        vm.LienHe = lienHe;
        return View(vm);
    }

    // GET: /Identity/Account/ChangePassword  (mọi tài khoản đã đăng nhập)
    [Authorize]
    public IActionResult ChangePassword() => View(new DoiMatKhauVM());

    // POST: /Identity/Account/ChangePassword
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(DoiMatKhauVM model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _userManager.ChangePasswordAsync(user, model.MatKhauHienTai, model.MatKhauMoi);
        if (result.Succeeded)
        {
            // Đổi mật khẩu làm mới security stamp -> đăng nhập lại để không bị đăng xuất ở phiên hiện tại
            await _signInManager.RefreshSignInAsync(user);
            TempData["success"] = "Đã đổi mật khẩu";
            return RedirectToAction(nameof(ChangePassword));
        }

        foreach (var error in result.Errors)
        {
            var truong = error.Code == "PasswordMismatch" ? nameof(model.MatKhauHienTai) : nameof(model.MatKhauMoi);
            ModelState.AddModelError(truong, LoiMatKhau.Dich(error));
        }
        return View(model);
    }

    // GET: /Identity/Account/Register
    [AllowAnonymous]
    public IActionResult Register(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        var model = new RegisterVM { RoleList = TaoDanhSachVaiTro() };
        return View(model);
    }

    // POST: /Identity/Account/Register
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVM model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        await DamBaoCacVaiTroTonTaiAsync();

        // Chỉ Admin mới được chọn vai trò; người tự đăng ký luôn là Student
        var laAdmin = User.IsInRole(SD.Role_Admin);
        var vaiTro = SD.Role_Student;
        if (laAdmin && !string.IsNullOrEmpty(model.Role))
        {
            if (VaiTroLabel.TatCa.Contains(model.Role))
            {
                vaiTro = model.Role;
            }
            else
            {
                ModelState.AddModelError(nameof(model.Role), "Vai trò không hợp lệ");
            }
        }

        if (!ModelState.IsValid)
        {
            model.RoleList = TaoDanhSachVaiTro();
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber,
            HoTen = model.FullName,
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(user, vaiTro);

            // Admin tạo tài khoản hộ người khác thì không đăng nhập vào tài khoản mới
            if (laAdmin)
            {
                TempData["success"] = $"Đã tạo tài khoản {user.Email} với vai trò {vaiTro}";
                return RedirectToAction(nameof(Register));
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            TempData["success"] = "Đăng ký thành công";
            return RedirectToLocal(returnUrl);
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        model.RoleList = TaoDanhSachVaiTro();
        return View(model);
    }

    // POST: /Identity/Account/Logout
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userId = _userManager.GetUserId(User);
        await _signInManager.SignOutAsync();
        if (userId != null)
        {
            _online.XoaNguoiDung(userId);
        }
        TempData["success"] = "Đã đăng xuất";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        TempData["error"] = "Bạn không có quyền truy cập trang này";
        return RedirectToAction("Index", "Home", new { area = "Customer" });
    }

    private async Task GhiLichSuDangNhapAsync(string userId)
    {
        var ip = HttpContext.Connection.RemoteIpAddress;
        if (ip is { IsIPv4MappedToIPv6: true })
        {
            ip = ip.MapToIPv4();
        }
        try
        {
            await _userService.GhiNhanDangNhapAsync(userId, ip?.ToString() ?? "", Request.Headers.UserAgent.ToString());
        }
        catch (Exception ex)
        {
            // Lỗi ghi lịch sử không được chặn người dùng đăng nhập
            _logger.LogWarning(ex, "Không ghi được lịch sử đăng nhập của tài khoản {UserId}", userId);
        }
    }

    private async Task GhiDangNhapThatBaiAsync(string email, LyDoDangNhapThatBai lyDo)
    {
        try
        {
            await _baoMatService.GhiNhanDangNhapThatBaiAsync(
                ChuanHoaIp.Chuoi(HttpContext.Connection.RemoteIpAddress), email, lyDo,
                Request.Headers.UserAgent.ToString());
        }
        catch (Exception ex)
        {
            // Lỗi ghi lịch sử không được làm hỏng trang đăng nhập
            _logger.LogWarning(ex, "Không ghi được lần đăng nhập thất bại");
        }
    }

    private async Task GuiEmailDatLaiMatKhauAsync(ApplicationUser user)
    {
        var khoaCache = $"quen-mat-khau:{user.Id}";
        if (_cache.TryGetValue(khoaCache, out _))
        {
            return;
        }

        // Khi chạy thật không lấy tên miền từ request: kẻ xấu có thể giả header Host
        // để liên kết trong email trỏ về máy của họ và lấy mất token
        var diaChiWeb = _emailOptions.DiaChiTrangWeb.TrimEnd('/');
        if (diaChiWeb.Length == 0)
        {
            if (!_moiTruong.IsDevelopment())
            {
                _logger.LogError("Chưa cấu hình Email:DiaChiTrangWeb nên không gửi được email đặt lại mật khẩu");
                return;
            }
            diaChiWeb = $"{Request.Scheme}://{Request.Host}";
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var lienKet = diaChiWeb + Url.Action(nameof(ResetPassword), "Account",
            new { area = "Identity", email = user.Email, code });

        var html = HtmlEncoder.Default;
        _hangDoiEmail.Them(new ThuCanGui(user.Email!, "Đặt lại mật khẩu",
            $"""
             <p>Xin chào {html.Encode(user.HoTen)},</p>
             <p>Hệ thống nhận được yêu cầu đặt lại mật khẩu cho tài khoản của bạn.</p>
             <p><a href="{html.Encode(lienKet)}">Bấm vào đây để đặt mật khẩu mới</a></p>
             <p>Liên kết có hiệu lực trong 1 giờ và chỉ dùng được một lần.</p>
             <p>Nếu bạn không yêu cầu, hãy bỏ qua email này, mật khẩu của bạn không thay đổi.</p>
             """));
        _cache.Set(khoaCache, true, ChoGuiLai);
    }

    private static string? GiaiMaToken(string? code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return null;
        }
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    // Chỉ chuyển hướng tới URL trong hệ thống, tránh open redirect
    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home", new { area = "Customer" });
    }

    // Danh sách vai trò chỉ hiển thị cho Admin, người dùng thường nhận danh sách rỗng
    private IEnumerable<SelectListItem> TaoDanhSachVaiTro()
    {
        if (!User.IsInRole(SD.Role_Admin))
        {
            return Enumerable.Empty<SelectListItem>();
        }

        return VaiTroLabel.TatCa.Select(r => new SelectListItem { Text = VaiTroLabel.Ten(r), Value = r }).ToList();
    }

    // Tạo từng vai trò nếu còn thiếu (trước đây chỉ kiểm tra Student)
    private async Task DamBaoCacVaiTroTonTaiAsync()
    {
        foreach (var role in VaiTroLabel.TatCa)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }
}
