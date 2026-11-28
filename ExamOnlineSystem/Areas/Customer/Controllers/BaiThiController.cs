using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Customer.Controllers;

// "Bài thi của tôi": mọi kỳ thi của sinh viên theo tiến độ làm bài (sắp thi, đang làm, đã nộp, có kết quả)
[Area("Customer")]
[Authorize(Policy = Quyen.DuThi)]
public class BaiThiController : SinhVienControllerBase
{
    public BaiThiController(ISinhVienService sinhVienService) : base(sinhVienService)
    {
    }

    // GET: /Customer/BaiThi?tab=sap-thi|dang-lam|da-nop|co-ket-qua
    public async Task<IActionResult> Index(string? tab)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        var vm = sinhVienId == null ? null : await SinhVienService.GetSinhVienDetailAsync(sinhVienId.Value, choSinhVien: true);
        if (vm == null)
        {
            return KhongCoHoSo();
        }

        var now = DateTime.UtcNow;
        var nhom = vm.LichThis.Where(l => !l.DaHuy).ToDictionary(l => l.LichThiId, l => HienThiCong.Nhom(l, now));
        ViewData["Nhom"] = nhom;
        ViewData["Tab"] = tab switch
        {
            "sap-thi" => NhomBaiThi.SapThi,
            "dang-lam" => NhomBaiThi.DangLam,
            "da-nop" => NhomBaiThi.DaNop,
            "co-ket-qua" => NhomBaiThi.CoKetQua,
            _ => (NhomBaiThi?)null
        };
        return View(vm);
    }
}
