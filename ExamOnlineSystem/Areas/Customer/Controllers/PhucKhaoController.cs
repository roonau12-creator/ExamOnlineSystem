using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Customer.Controllers;

// Phúc khảo của sinh viên đang đăng nhập: gửi yêu cầu, theo dõi tiến trình, xem phản hồi.
// Điều kiện gửi (bài của mình, đã công bố, trong hạn, mỗi lượt một lần) được kiểm tra ở ChamThiService.
[Area("Customer")]
[Authorize(Policy = Quyen.DuThi)]
public class PhucKhaoController : SinhVienControllerBase
{
    private readonly IChamThiService _chamThiService;

    public PhucKhaoController(ISinhVienService sinhVienService, IChamThiService chamThiService) : base(sinhVienService)
    {
        _chamThiService = chamThiService;
    }

    // GET: /Customer/PhucKhao – lịch sử yêu cầu và các bài còn gửi được
    public async Task<IActionResult> Index()
    {
        var sinhVienId = await LaySinhVienIdAsync();
        return sinhVienId == null ? KhongCoHoSo() : View(await _chamThiService.GetPhucKhaoCuaToiAsync(sinhVienId.Value));
    }

    // GET: /Customer/PhucKhao/Create?lanThiId=7
    public async Task<IActionResult> Create(int? lanThiId)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return KhongCoHoSo();
        }
        var trang = await _chamThiService.GetPhucKhaoCuaToiAsync(sinhVienId.Value);
        // Lượt đã có đơn: mở luôn trang theo dõi
        if (lanThiId != null && trang.Dons.Any(d => d.LanThiId == lanThiId))
        {
            TempData["error"] = "Bài thi này đã có yêu cầu phúc khảo";
            return RedirectToAction(nameof(Details), new { id = lanThiId });
        }
        return View(new GuiPhucKhaoVM
        {
            ConGuiDuoc = trang.ConGuiDuoc,
            LanThiId = trang.ConGuiDuoc.Any(l => l.LanThiId == lanThiId) ? lanThiId : null
        });
    }

    // POST: /Customer/PhucKhao/Submit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(GuiPhucKhaoVM vm)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return KhongCoHoSo();
        }

        if (ModelState.IsValid)
        {
            var (success, message) = await _chamThiService.GuiPhucKhaoAsync(sinhVienId.Value, vm.LanThiId!.Value, vm.LyDo.Trim());
            if (success)
            {
                TempData["success"] = message;
                return RedirectToAction(nameof(Details), new { id = vm.LanThiId });
            }
            ModelState.AddModelError(string.Empty, message);
        }

        vm.ConGuiDuoc = (await _chamThiService.GetPhucKhaoCuaToiAsync(sinhVienId.Value)).ConGuiDuoc;
        return View(nameof(Create), vm);
    }

    // GET: /Customer/PhucKhao/Details/7 (id = Id lượt thi) – tiến trình và phản hồi của yêu cầu
    public async Task<IActionResult> Details(int id)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return KhongCoHoSo();
        }
        var don = (await _chamThiService.GetPhucKhaoCuaToiAsync(sinhVienId.Value)).Dons.FirstOrDefault(d => d.LanThiId == id);
        return don == null ? NotFound() : View(don);
    }
}
