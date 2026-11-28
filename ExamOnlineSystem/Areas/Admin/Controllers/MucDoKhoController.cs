using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Mức độ khó dùng chung cho toàn ngân hàng câu hỏi nên chỉ Admin được thay đổi
[Area("Admin")]
[Authorize(Roles = SD.Role_Admin)]
public class MucDoKhoController : Controller
{
    private readonly IMucDoKhoService _mucDoService;

    public MucDoKhoController(IMucDoKhoService mucDoService)
    {
        _mucDoService = mucDoService;
    }

    // GET: /Admin/MucDoKho
    public async Task<IActionResult> Index()
    {
        ViewData["SoCau"] = await _mucDoService.DemCauHoiAsync();
        return View((await _mucDoService.LayDanhSachAsync()).TatCa);
    }

    public async Task<IActionResult> Create()
    {
        var ds = (await _mucDoService.LayDanhSachAsync()).TatCa;
        return View(new MucDoKho { ThuTu = ds.Count == 0 ? 1 : Math.Min(ds.Max(m => m.ThuTu) + 1, 1000) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MucDoKho mucDo)
    {
        mucDo.Id = 0; // Id do database cấp
        await KiemTraAsync(mucDo, null);
        if (!ModelState.IsValid)
        {
            return View(mucDo);
        }

        await _mucDoService.CreateAsync(mucDo);
        TempData["success"] = $"Đã thêm mức độ \"{mucDo.TenMucDo}\"";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var mucDo = await _mucDoService.GetByIdAsync(id);
        return mucDo == null ? NotFound() : View(mucDo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, MucDoKho mucDo)
    {
        if (id != mucDo.Id)
        {
            return NotFound();
        }
        await KiemTraAsync(mucDo, id);
        if (!ModelState.IsValid)
        {
            return View(mucDo);
        }
        if (!await _mucDoService.UpdateAsync(mucDo))
        {
            return NotFound();
        }

        TempData["success"] = $"Đã cập nhật mức độ \"{mucDo.TenMucDo}\"";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, message) = await _mucDoService.DeleteAsync(id);
        TempData[success ? "success" : "error"] = message;
        return RedirectToAction(nameof(Index));
    }

    private async Task KiemTraAsync(MucDoKho mucDo, int? boQuaId)
    {
        mucDo.TenMucDo = mucDo.TenMucDo?.Trim() ?? string.Empty;
        mucDo.MoTa = string.IsNullOrWhiteSpace(mucDo.MoTa) ? null : mucDo.MoTa.Trim();
        if (mucDo.TenMucDo.Length > 0 && await _mucDoService.TenDaTonTaiAsync(mucDo.TenMucDo, boQuaId))
        {
            ModelState.AddModelError(nameof(mucDo.TenMucDo), "Tên mức độ này đã có");
        }
        // Nhập số vào ô tên sẽ lẫn với cách ghi mức độ bằng số thứ tự trong file nhập
        if (int.TryParse(mucDo.TenMucDo, out _))
        {
            ModelState.AddModelError(nameof(mucDo.TenMucDo), "Tên mức độ không được chỉ gồm chữ số");
        }
        if (!MucDoKho.MauSacCo.ContainsKey(mucDo.MauSac ?? ""))
        {
            ModelState.AddModelError(nameof(mucDo.MauSac), "Màu không hợp lệ");
        }
    }
}
