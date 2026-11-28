using ClosedXML.Excel;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Quyen.DanhMucQuanLy)]
public class LopController : Controller
{
    private readonly ILopService _lopService;
    private readonly IKhoaService _khoaService;

    public LopController(ILopService lopService, IKhoaService khoaService)
    {
        _lopService = lopService;
        _khoaService = khoaService;
    }

    // GET: /Admin/Lop – dữ liệu bảng được lop.js tải qua GetAllLop
    // GET: /Admin/Lop?khoaId=6 (khoaId: chọn sẵn khoa trong bộ lọc)
    public async Task<IActionResult> Index(int? khoaId)
    {
        await LoadKhoaList(khoaId);
        return View();
    }

    // GET: /Admin/Lop/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lop = await _lopService.GetLopByIdAsync(id.Value);
        if (lop == null)
        {
            return NotFound();
        }

        var vm = new LopDetailVM
        {
            Lop = lop,
            SinhViens = await _lopService.GetSinhViensByLopAsync(lop.Id)
        };
        return View(vm);
    }

    // GET: /Admin/Lop/Create
    public async Task<IActionResult> Create()
    {
        await LoadKhoaList();
        return View(new Lop());
    }

    // POST: /Admin/Lop/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Lop lop)
    {
        if (lop.KhoaId > 0 && await _khoaService.GetKhoaByIdAsync(lop.KhoaId) == null)
        {
            ModelState.AddModelError(nameof(Lop.KhoaId), "Vui lòng chọn khoa hợp lệ");
        }

        if (!string.IsNullOrWhiteSpace(lop.MaLop) && await _lopService.MaLopExistsAsync(lop.MaLop))
        {
            ModelState.AddModelError(nameof(Lop.MaLop), $"Mã lớp \"{lop.MaLop.Trim()}\" đã tồn tại");
        }

        if (!ModelState.IsValid)
        {
            await LoadKhoaList(lop.KhoaId);
            return View(lop);
        }

        await _lopService.CreateLopAsync(lop);
        TempData["success"] = "Thêm lớp thành công";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Lop/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lop = await _lopService.GetLopByIdAsync(id.Value);
        if (lop == null)
        {
            return NotFound();
        }

        await LoadKhoaList(lop.KhoaId);
        return View(lop);
    }

    // POST: /Admin/Lop/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, Lop lop)
    {
        if (id != lop.Id)
        {
            return NotFound();
        }

        if (lop.KhoaId > 0 && await _khoaService.GetKhoaByIdAsync(lop.KhoaId) == null)
        {
            ModelState.AddModelError(nameof(Lop.KhoaId), "Vui lòng chọn khoa hợp lệ");
        }

        if (!string.IsNullOrWhiteSpace(lop.MaLop) && await _lopService.MaLopExistsAsync(lop.MaLop, lop.Id))
        {
            ModelState.AddModelError(nameof(Lop.MaLop), $"Mã lớp \"{lop.MaLop.Trim()}\" đã tồn tại");
        }

        if (!ModelState.IsValid)
        {
            await LoadKhoaList(lop.KhoaId);
            return View(lop);
        }

        if (!await _lopService.UpdateLopAsync(lop))
        {
            return NotFound();
        }

        TempData["success"] = "Cập nhật lớp thành công";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Lop/Import
    public IActionResult Import()
    {
        return View();
    }

    // POST: /Admin/Lop/Import – có bất kỳ dòng lỗi nào thì không nhập dữ liệu
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> Import(IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Vui lòng chọn file Excel");
            return View();
        }

        if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "Chỉ hỗ trợ file .xlsx");
            return View();
        }

        var khoas = (await _khoaService.GetAllKhoaByAsync()).ToList();
        var errors = new List<string>();
        var rows = new List<Lop>();
        var maTrongFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheets.First();
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;

            // Xác định cột theo tiêu đề ở dòng 1 (không phụ thuộc thứ tự cột);
            // nếu không nhận ra tiêu đề thì dùng thứ tự mặc định A-B-C.
            int colMa = 1, colTen = 2, colKhoa = 3;
            var lastCol = sheet.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
            for (var c = 1; c <= lastCol; c++)
            {
                var h = sheet.Cell(1, c).GetFormattedString().Trim().ToLowerInvariant();
                if (h.Contains("mã lớp")) colMa = c;
                else if (h.Contains("tên lớp")) colTen = c;
                else if (h.Contains("mã khoa") || h == "khoa") colKhoa = c;
            }

            for (var r = 2; r <= lastRow; r++)
            {
                var ma = sheet.Cell(r, colMa).GetFormattedString().Trim();
                var ten = sheet.Cell(r, colTen).GetFormattedString().Trim();
                var maKhoa = sheet.Cell(r, colKhoa).GetFormattedString().Trim();

                if (ma == "" && ten == "" && maKhoa == "")
                {
                    continue; // bỏ qua dòng trống
                }

                var ok = true;
                if (ma == "") { errors.Add($"Dòng {r}: thiếu mã lớp"); ok = false; }
                else if (!maTrongFile.Add(ma)) { errors.Add($"Dòng {r}: mã lớp \"{ma}\" bị trùng trong file"); ok = false; }

                if (ten == "") { errors.Add($"Dòng {r}: thiếu tên lớp"); ok = false; }

                Khoa? khoa = null;
                if (maKhoa == "")
                {
                    errors.Add($"Dòng {r}: thiếu mã khoa"); ok = false;
                }
                else
                {
                    khoa = khoas.FirstOrDefault(k => k.MaKhoa.Equals(maKhoa, StringComparison.OrdinalIgnoreCase));
                    if (khoa == null) { errors.Add($"Dòng {r}: không tìm thấy khoa có mã \"{maKhoa}\""); ok = false; }
                }

                if (ok)
                {
                    rows.Add(new Lop { MaLop = ma, TenLop = ten, KhoaId = khoa!.Id });
                }
            }
        }
        catch (Exception)
        {
            ModelState.AddModelError(string.Empty, "Không đọc được file Excel. Vui lòng kiểm tra lại định dạng file.");
            return View();
        }

        if (errors.Count > 0)
        {
            ViewBag.Errors = errors;
            return View();
        }

        if (rows.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "File không có dữ liệu lớp nào");
            return View();
        }

        var (added, updated) = await _lopService.ImportLopAsync(rows);
        TempData["success"] = $"Nhập Excel thành công: thêm mới {added}, cập nhật {updated} lớp";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Lop/DownloadTemplate – file mẫu kèm sheet danh sách mã khoa
    public async Task<IActionResult> DownloadTemplate()
    {
        var khoas = (await _khoaService.GetAllKhoaByAsync()).ToList();

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Lop");
        sheet.Cell(1, 1).Value = "Mã lớp";
        sheet.Cell(1, 2).Value = "Tên lớp";
        sheet.Cell(1, 3).Value = "Mã khoa";
        sheet.Column(1).Style.NumberFormat.Format = "@"; // giữ số 0 đầu
        sheet.Column(3).Style.NumberFormat.Format = "@";
        sheet.Cell(2, 1).Value = "LOP01";
        sheet.Cell(2, 2).Value = "Tên lớp mẫu";
        sheet.Cell(2, 3).Value = khoas.FirstOrDefault()?.MaKhoa ?? "";
        StyleHeader(sheet.Range(1, 1, 1, 3));
        sheet.Columns().AdjustToContents();

        // Sheet tham khảo: danh sách khoa hiện có
        var dsKhoa = workbook.Worksheets.Add("DanhSachKhoa");
        dsKhoa.Cell(1, 1).Value = "Mã khoa";
        dsKhoa.Cell(1, 2).Value = "Tên khoa";
        dsKhoa.Column(1).Style.NumberFormat.Format = "@";
        for (var i = 0; i < khoas.Count; i++)
        {
            dsKhoa.Cell(i + 2, 1).Value = khoas[i].MaKhoa;
            dsKhoa.Cell(i + 2, 2).Value = khoas[i].TenKhoa;
        }
        StyleHeader(dsKhoa.Range(1, 1, 1, 2));
        dsKhoa.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "MauNhapLop.xlsx");
    }

    private static void StyleHeader(IXLRange header)
    {
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
    }

    // GET: /Admin/Lop/PhanSinhVien/5 –phân sinh viên vào lớp (danh sách ứng viên do lop-phansinhvien.js tải)
    public async Task<IActionResult> PhanSinhVien(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lop = await _lopService.GetLopByIdAsync(id.Value);
        if (lop == null)
        {
            return NotFound();
        }

        var vm = new PhanSinhVienVaoLopVM
        {
            Lop = lop,
            SinhVienTrongLop = await _lopService.GetSinhVienChonByLopAsync(lop.Id),
            LopKhac = await _lopService.GetLopKhacAsync(lop.Id),
            // Cảnh báo của lần phân lớp vừa thực hiện (đặt trong POST, hiện sau redirect)
            CanhBao = TempData["phanLopCanhBao"] is string json && !string.IsNullOrEmpty(json)
                ? System.Text.Json.JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>()
                : new List<string>()
        };
        return View(vm);
    }

    // POST: /Admin/Lop/ThemSinhVienVaoLop – đưa sinh viên của lớp khác vào lớp này
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemSinhVienVaoLop(int lopId, int[]? sinhVienIds)
    {
        if (lopId <= 0)
        {
            return NotFound();
        }

        GhiKetQua(await _lopService.ChuyenSinhVienVaoLopAsync(lopId, sinhVienIds ?? Array.Empty<int>()));
        return RedirectToAction(nameof(PhanSinhVien), new { id = lopId });
    }

    // POST: /Admin/Lop/ChuyenSinhVienSangLop – chuyển sinh viên của lớp này sang một lớp khác
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChuyenSinhVienSangLop(int lopId, int lopDichId, int[]? sinhVienIds)
    {
        if (lopId <= 0)
        {
            return NotFound();
        }

        if (lopDichId <= 0)
        {
            TempData["error"] = "Vui lòng chọn lớp cần chuyển sinh viên sang";
            return RedirectToAction(nameof(PhanSinhVien), new { id = lopId });
        }

        if (lopDichId == lopId)
        {
            TempData["error"] = "Lớp chuyển đến phải khác lớp hiện tại";
            return RedirectToAction(nameof(PhanSinhVien), new { id = lopId });
        }

        GhiKetQua(await _lopService.ChuyenSinhVienVaoLopAsync(lopDichId, sinhVienIds ?? Array.Empty<int>()));
        return RedirectToAction(nameof(PhanSinhVien), new { id = lopId });
    }

    // Kết quả phân lớp -> toast (thành công/lỗi) + danh sách cảnh báo hiện trên trang sau redirect
    private void GhiKetQua(PhanLopResult kq)
    {
        if (kq.Success)
        {
            TempData["success"] = kq.Message;
        }
        else
        {
            TempData["error"] = kq.Message;
        }

        if (kq.CanhBao.Count > 0)
        {
            TempData["phanLopCanhBao"] = System.Text.Json.JsonSerializer.Serialize(kq.CanhBao);
        }
    }

    private async Task LoadKhoaList(int? selectedId = null)
    {
        var khoas = await _khoaService.GetAllKhoaByAsync();
        ViewData["KhoaList"] = new SelectList(khoas, nameof(Khoa.Id), nameof(Khoa.TenKhoa), selectedId);
    }

    #region CALL API

    public async Task<IActionResult> GetAllLop()
    {
        var lops = await _lopService.GetAllLopAsync();
        var soSinhVien = await _lopService.CountSinhVienByLopAsync();

        var data = lops.Select(l => new
        {
            l.Id,
            l.MaLop,
            l.TenLop,
            l.KhoaId,
            TenKhoa = l.Khoa?.TenKhoa ?? "",
            SoSinhVien = soSinhVien.GetValueOrDefault(l.Id)
        });
        return Json(new { data });
    }

    // Ứng viên để phân vào lớp: sinh viên đang thuộc lớp khác
    public async Task<IActionResult> GetSinhVienNgoaiLop(int? lopId)
    {
        if (lopId == null || lopId <= 0)
        {
            return Json(new { data = Array.Empty<object>() });
        }

        var sinhViens = await _lopService.GetSinhVienNgoaiLopAsync(lopId.Value);
        var data = sinhViens.Select(s => new
        {
            s.Id,
            s.MaSinhVien,
            s.HoTen,
            NgaySinh = s.NgaySinh.ToString("dd/MM/yyyy"),
            GioiTinh = s.GioiTinh ? "Nam" : "Nữ",
            s.Email,
            s.LopId,
            s.MaLop,
            s.TenLop,
            s.KhoaId,
            s.TenKhoa
        });
        return Json(new { data });
    }

    [HttpDelete]
    [ValidateAntiForgeryToken] // token gửi qua header "RequestVerificationToken" từ lop.js
    public async Task<IActionResult> DeleteLop(int? id)
    {
        if (id == null || id == 0)
        {
            return Json(new { success = false, message = "id không hợp lệ" });
        }

        var (success, message) = await _lopService.DeleteLopAsync(id.Value);
        return Json(new { success, message });
    }

    #endregion
}
