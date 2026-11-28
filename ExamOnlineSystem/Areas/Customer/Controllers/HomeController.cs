using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Customer.Controllers;

[Area("Customer")]
public class HomeController : SinhVienControllerBase
{
    public HomeController(ISinhVienService sinhVienService) : base(sinhVienService)
    {
    }

    // Trang chủ: sinh viên thấy bảng điều khiển của mình; người khác thấy trang giới thiệu
    public async Task<IActionResult> Index()
    {
        if (User.LaThiSinh())
        {
            var sinhVienId = await LaySinhVienIdAsync();
            var vm = sinhVienId == null ? null : await SinhVienService.GetSinhVienDetailAsync(sinhVienId.Value, choSinhVien: true);
            return View("DashboardSinhVien", vm);
        }

        return View();
    }

    // GET: /Customer/Home/CaiDat – tùy chọn giao diện (lưu trên trình duyệt)
    [Authorize(Policy = Quyen.DuThi)]
    public IActionResult CaiDat() => View();

    // GET: /Customer/Home/TroGiup – câu hỏi thường gặp và liên hệ hỗ trợ
    [Authorize(Policy = Quyen.DuThi)]
    public IActionResult TroGiup() => View();
}
