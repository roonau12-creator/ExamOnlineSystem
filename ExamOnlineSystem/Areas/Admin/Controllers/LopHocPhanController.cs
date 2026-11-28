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
public class LopHocPhanController : Controller
{
    private readonly ILopHocPhanService _lopHocPhanService;
    private readonly IHocPhanService _hocPhanService;
    private readonly INamHocService _namHocService;

    public LopHocPhanController(ILopHocPhanService lopHocPhanService,
        IHocPhanService hocPhanService,
        INamHocService namHocService)
    {
        _lopHocPhanService = lopHocPhanService;
        _hocPhanService = hocPhanService;
        _namHocService = namHocService;
    }

    // GET: /Admin/LopHocPhan – dữ liệu bảng được lophocphan.js tải qua GetAllLopHocPhan
    // GET: /Admin/LopHocPhan?namHocId=7&hocKy=1
    // Không có namHocId -> chọn sẵn năm học hiện tại; namHocId=0 -> tất cả năm học
    public async Task<IActionResult> Index(int? namHocId, int? hocKy)
    {
        var namHocs = (await _namHocService.GetAllNamHocAsync()).ToList();
        namHocId ??= namHocs.FirstOrDefault(n => n.LaNamHienTai)?.Id ?? 0;

        ViewData["NamHocList"] = namHocs.Select(n => new SelectListItem
        {
            Value = n.Id.ToString(),
            Text = n.MaNamHoc + (n.LaNamHienTai ? " (hiện tại)" : ""),
            Selected = n.Id == namHocId
        }).ToList();
        ViewData["HocKyList"] = LopHocPhanLabel.TatCaHocKy.Select(k => new SelectListItem
        {
            Value = k.ToString(),
            Text = LopHocPhanLabel.TenHocKy(k),
            Selected = k == hocKy
        }).ToList();
        return View();
    }

    // GET: /Admin/LopHocPhan/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var vm = await _lopHocPhanService.GetChiTietAsync(id.Value);
        if (vm == null)
        {
            return NotFound();
        }

        return View(vm);
    }

    // GET: /Admin/LopHocPhan/Create
    public async Task<IActionResult> Create()
    {
        var namHocHienTai = await _namHocService.GetNamHocHienTaiAsync();
        var lopHocPhan = new LopHocPhan
        {
            NamHocId = namHocHienTai?.Id ?? 0,
            HocKy = 1,
            SiSoToiDa = 60
        };

        await LoadDanhMuc(lopHocPhan);
        return View(lopHocPhan);
    }

    // POST: /Admin/LopHocPhan/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LopHocPhan lopHocPhan)
    {
        await KiemTraAsync(lopHocPhan);

        if (!ModelState.IsValid)
        {
            await LoadDanhMuc(lopHocPhan);
            return View(lopHocPhan);
        }

        var moi = await _lopHocPhanService.CreateLopHocPhanAsync(lopHocPhan);
        TempData["success"] = "Thêm lớp học phần thành công. Hãy phân công giảng viên và sinh viên.";
        return RedirectToAction(nameof(PhanCong), new { id = moi.Id });
    }

    // GET: /Admin/LopHocPhan/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lopHocPhan = await _lopHocPhanService.GetLopHocPhanByIdAsync(id.Value);
        if (lopHocPhan == null)
        {
            return NotFound();
        }

        await LoadDanhMuc(lopHocPhan);
        return View(lopHocPhan);
    }

    // POST: /Admin/LopHocPhan/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, LopHocPhan lopHocPhan)
    {
        if (id != lopHocPhan.Id)
        {
            return NotFound();
        }

        await KiemTraAsync(lopHocPhan, lopHocPhan.Id);

        // Không hạ sĩ số tối đa xuống dưới số sinh viên đang có
        var soSinhVien = await _lopHocPhanService.DemSinhVienAsync(lopHocPhan.Id);
        if (lopHocPhan.SiSoToiDa < soSinhVien)
        {
            ModelState.AddModelError(nameof(LopHocPhan.SiSoToiDa),
                $"Lớp học phần đang có {soSinhVien} sinh viên nên sĩ số tối đa không được nhỏ hơn {soSinhVien}");
        }

        if (!ModelState.IsValid)
        {
            await LoadDanhMuc(lopHocPhan);
            return View(lopHocPhan);
        }

        if (!await _lopHocPhanService.UpdateLopHocPhanAsync(lopHocPhan))
        {
            return NotFound();
        }

        TempData["success"] = "Cập nhật lớp học phần thành công";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/LopHocPhan/PhanCong/5 – phân công giảng viên, sinh viên
    // (danh sách ứng viên do lophocphan-phancong.js tải qua Ajax)
    public async Task<IActionResult> PhanCong(int? id, string? tab)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lopHocPhan = await _lopHocPhanService.GetLopHocPhanByIdAsync(id.Value);
        if (lopHocPhan == null)
        {
            return NotFound();
        }

        var vm = new PhanCongLopHocPhanVM
        {
            LopHocPhan = lopHocPhan,
            GiaoVienTrongLop = await _lopHocPhanService.GetGiaoVienTrongLopAsync(lopHocPhan.Id),
            SinhVienTrongLop = await _lopHocPhanService.GetSinhVienTrongLopAsync(lopHocPhan.Id),
            Tab = tab == "sinhvien" ? "sinhvien" : "giaovien",
            // Cảnh báo của lần phân công vừa thực hiện (đặt trong POST, hiện sau redirect)
            CanhBao = TempData["phanCongCanhBao"] is string json && !string.IsNullOrEmpty(json)
                ? System.Text.Json.JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>()
                : new List<string>()
        };
        return View(vm);
    }

    // POST: /Admin/LopHocPhan/PhanCongGiaoVien – phân công giảng viên vào lớp học phần
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PhanCongGiaoVien(int lopHocPhanId, int[]? giaoVienIds, int vaiTro)
    {
        if (lopHocPhanId <= 0)
        {
            return NotFound();
        }

        GhiKetQua(await _lopHocPhanService.PhanCongGiaoVienAsync(
            lopHocPhanId, giaoVienIds ?? Array.Empty<int>(), vaiTro));
        return RedirectToAction(nameof(PhanCong), new { id = lopHocPhanId, tab = "giaovien" });
    }

    // POST: /Admin/LopHocPhan/DoiVaiTroGiaoVien – đổi vai trò phụ trách / trợ giảng
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiVaiTroGiaoVien(int lopHocPhanId, int giaoVienId, int vaiTro)
    {
        if (lopHocPhanId <= 0)
        {
            return NotFound();
        }

        GhiKetQua(await _lopHocPhanService.DoiVaiTroGiaoVienAsync(lopHocPhanId, giaoVienId, vaiTro));
        return RedirectToAction(nameof(PhanCong), new { id = lopHocPhanId, tab = "giaovien" });
    }

    // POST: /Admin/LopHocPhan/BoGiaoVien – bỏ phân công giảng viên
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BoGiaoVien(int lopHocPhanId, int[]? giaoVienIds)
    {
        if (lopHocPhanId <= 0)
        {
            return NotFound();
        }

        GhiKetQua(await _lopHocPhanService.BoGiaoVienAsync(lopHocPhanId, giaoVienIds ?? Array.Empty<int>()));
        return RedirectToAction(nameof(PhanCong), new { id = lopHocPhanId, tab = "giaovien" });
    }

    // POST: /Admin/LopHocPhan/ThemSinhVien – phân sinh viên vào lớp học phần
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemSinhVien(int lopHocPhanId, int[]? sinhVienIds)
    {
        if (lopHocPhanId <= 0)
        {
            return NotFound();
        }

        GhiKetQua(await _lopHocPhanService.ThemSinhVienAsync(lopHocPhanId, sinhVienIds ?? Array.Empty<int>()));
        return RedirectToAction(nameof(PhanCong), new { id = lopHocPhanId, tab = "sinhvien" });
    }

    // POST: /Admin/LopHocPhan/BoSinhVien – bỏ sinh viên khỏi lớp học phần
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BoSinhVien(int lopHocPhanId, int[]? sinhVienIds)
    {
        if (lopHocPhanId <= 0)
        {
            return NotFound();
        }

        GhiKetQua(await _lopHocPhanService.BoSinhVienAsync(lopHocPhanId, sinhVienIds ?? Array.Empty<int>()));
        return RedirectToAction(nameof(PhanCong), new { id = lopHocPhanId, tab = "sinhvien" });
    }

    #region  NHẬP EXCEL

    public IActionResult Import()
    {
        return View();
    }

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

        var hocPhanTheoMa = (await _hocPhanService.GetAllHocPhanAsync())
            .GroupBy(h => h.MaHocPhan.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
        var namHocTheoMa = (await _namHocService.GetAllNamHocAsync())
            .GroupBy(n => ChuanHoaMaNamHoc(n.MaNamHoc))
            .ToDictionary(g => g.Key, g => g.First().Id);
        // Số sinh viên của các lớp đã có: không được hạ sĩ số tối đa xuống dưới số này
        var soSinhVien = (await _lopHocPhanService.GetAllLopHocPhanAsync())
            .GroupBy(l => l.MaLopHocPhan.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().SoSinhVien, StringComparer.OrdinalIgnoreCase);

        var errors = new List<string>();
        var rows = new List<LopHocPhanImportRow>();
        var daCoTrongFile = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); // mã -> dòng đầu tiên

        try
        {
            using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheets.First();
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;

            for (var r = 2; r <= lastRow; r++)
            {
                string O(int c) => sheet.Cell(r, c).GetFormattedString().Trim();
                var ma = O(1); var ten = O(2); var maHp = O(3); var maNam = O(4);
                var kyText = O(5); var siSoText = O(6); var ghiChu = O(7);
                if (new[] { ma, ten, maHp, maNam, kyText, siSoText, ghiChu }.All(x => x == ""))
                {
                    continue; // bỏ qua dòng trống
                }

                var loi = new List<string>();
                if (ma == "") loi.Add("thiếu mã lớp học phần");
                else if (ma.Length > 50) loi.Add("mã lớp học phần tối đa 50 ký tự");
                else if (!daCoTrongFile.TryAdd(ma, r)) loi.Add($"mã lớp học phần \"{ma}\" trùng với dòng {daCoTrongFile[ma]}");

                if (ten == "") loi.Add("thiếu tên lớp học phần");
                else if (ten.Length > 200) loi.Add("tên lớp học phần tối đa 200 ký tự");

                var hocPhanId = 0;
                if (maHp == "") loi.Add("thiếu mã học phần");
                else if (!hocPhanTheoMa.TryGetValue(maHp, out hocPhanId)) loi.Add($"không tìm thấy học phần có mã \"{maHp}\"");

                var namHocId = 0;
                if (maNam == "") loi.Add("thiếu năm học");
                else if (!namHocTheoMa.TryGetValue(ChuanHoaMaNamHoc(maNam), out namHocId)) loi.Add($"không tìm thấy năm học \"{maNam}\"");

                var hocKy = DocHocKy(kyText);
                if (hocKy == null) loi.Add($"học kỳ \"{kyText}\" không hợp lệ (Học kỳ 1 / Học kỳ 2 / Học kỳ hè)");

                int? siSo = null;
                if (siSoText != "")
                {
                    if (!int.TryParse(siSoText, out var n) || n < 1 || n > 500)
                        loi.Add($"sĩ số tối đa \"{siSoText}\" không hợp lệ (số nguyên từ 1 đến 500)");
                    else if (soSinhVien.TryGetValue(ma, out var dangCo) && n < dangCo)
                        loi.Add($"lớp đang có {dangCo} sinh viên nên sĩ số tối đa không được nhỏ hơn {dangCo}");
                    else siSo = n;
                }

                if (ghiChu.Length > 500) loi.Add("ghi chú tối đa 500 ký tự");

                if (loi.Count > 0)
                {
                    errors.AddRange(loi.Select(l => $"Dòng {r}: {l}"));
                    continue;
                }
                rows.Add(new LopHocPhanImportRow(ma, ten, hocPhanId, namHocId, hocKy!.Value, siSo,
                    ghiChu == "" ? null : ghiChu));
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
            ModelState.AddModelError(string.Empty, "File không có dữ liệu lớp học phần nào");
            return View();
        }

        var (added, updated) = await _lopHocPhanService.ImportLopHocPhanAsync(rows);
        TempData["success"] = $"Nhập Excel thành công: thêm mới {added}, cập nhật {updated} lớp học phần";
        // Hiện tất cả năm học để thấy ngay các lớp vừa nhập (có thể không thuộc năm học hiện tại)
        return RedirectToAction(nameof(Index), new { namHocId = 0 });
    }

    public async Task<IActionResult> DownloadTemplate()
    {
        var hocPhans = (await _hocPhanService.GetAllHocPhanAsync()).ToList();
        var namHocs = (await _namHocService.GetAllNamHocAsync()).ToList();

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("LopHocPhan");
        string[] tieuDe =
        {
            "Mã lớp học phần", "Tên lớp học phần", "Mã học phần", "Năm học", "Học kỳ", "Sĩ số tối đa", "Ghi chú"
        };
        for (var i = 0; i < tieuDe.Length; i++) sheet.Cell(1, i + 1).Value = tieuDe[i];
        foreach (var c in new[] { 1, 3, 4 }) sheet.Column(c).Style.NumberFormat.Format = "@"; // giữ số 0 đầu

        object[] mau =
        {
            "MAU-LHP01", "Lớp học phần mẫu (xóa dòng này trước khi nhập)", hocPhans.FirstOrDefault()?.MaHocPhan ?? "",
            (namHocs.FirstOrDefault(n => n.LaNamHienTai) ?? namHocs.FirstOrDefault())?.MaNamHoc ?? "",
            LopHocPhanLabel.TenHocKy(1), 60, ""
        };
        for (var i = 0; i < mau.Length; i++) sheet.Cell(2, i + 1).Value = XLCellValue.FromObject(mau[i]);
        StyleHeader(sheet.Range(1, 1, 1, tieuDe.Length));

        // Sheet tham khảo: học phần và năm học hiện có
        var refHp = workbook.Worksheets.Add("DanhSachHocPhan");
        refHp.Cell(1, 1).Value = "Mã học phần";
        refHp.Cell(1, 2).Value = "Tên học phần";
        refHp.Cell(1, 3).Value = "Môn học";
        refHp.Column(1).Style.NumberFormat.Format = "@";
        for (var i = 0; i < hocPhans.Count; i++)
        {
            refHp.Cell(i + 2, 1).Value = hocPhans[i].MaHocPhan;
            refHp.Cell(i + 2, 2).Value = hocPhans[i].TenHocPhan;
            refHp.Cell(i + 2, 3).Value = hocPhans[i].MonHoc?.TenMonHoc;
        }
        StyleHeader(refHp.Range(1, 1, 1, 3));
        refHp.Columns().AdjustToContents();

        var refNam = workbook.Worksheets.Add("DanhSachNamHoc");
        refNam.Cell(1, 1).Value = "Năm học";
        refNam.Cell(1, 2).Value = "Tên năm học";
        refNam.Column(1).Style.NumberFormat.Format = "@";
        for (var i = 0; i < namHocs.Count; i++)
        {
            refNam.Cell(i + 2, 1).Value = namHocs[i].MaNamHoc;
            refNam.Cell(i + 2, 2).Value = namHocs[i].TenNamHoc;
        }
        StyleHeader(refNam.Range(1, 1, 1, 2));
        refNam.Columns().AdjustToContents();

        // Dropdown chọn sẵn ngay trong file mẫu
        if (hocPhans.Count > 0)
        {
            sheet.Range("C2:C1000").CreateDataValidation().List(refHp.Range(2, 1, hocPhans.Count + 1, 1));
        }
        if (namHocs.Count > 0)
        {
            sheet.Range("D2:D1000").CreateDataValidation().List(refNam.Range(2, 1, namHocs.Count + 1, 1));
        }
        var dsHocKy = string.Join(",", LopHocPhanLabel.TatCaHocKy.Select(LopHocPhanLabel.TenHocKy));
        sheet.Range("E2:E1000").CreateDataValidation().List($"\"{dsHocKy}\"");
        sheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "MauNhapLopHocPhan.xlsx");
    }

    private static void StyleHeader(IXLRange header)
    {
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
    }

    // "2025 – 2026" và "2025-2026" là cùng một năm học
    private static string ChuanHoaMaNamHoc(string s) =>
        string.Concat(s.Where(c => !char.IsWhiteSpace(c))).Replace('–', '-').ToLowerInvariant();

    private static int? DocHocKy(string s) =>
        string.Join(' ', s.Normalize().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) switch
        {
            "1" or "học kỳ 1" or "học kì 1" or "hk1" => 1,
            "2" or "học kỳ 2" or "học kì 2" or "hk2" => 2,
            "3" or "học kỳ hè" or "học kì hè" or "hè" or "hk3" => 3,
            _ => null
        };

    #endregion

    // Kết quả phân công -> toast (thành công/lỗi) + danh sách cảnh báo hiện trên trang sau redirect
    private void GhiKetQua(PhanCongResult kq)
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
            TempData["phanCongCanhBao"] = System.Text.Json.JsonSerializer.Serialize(kq.CanhBao);
        }
    }

    // Kiểm tra nghiệp vụ dùng chung cho Thêm / Sửa
    private async Task KiemTraAsync(LopHocPhan lopHocPhan, int? excludeId = null)
    {
        if (!string.IsNullOrWhiteSpace(lopHocPhan.MaLopHocPhan)
            && await _lopHocPhanService.MaLopHocPhanExistsAsync(lopHocPhan.MaLopHocPhan, excludeId))
        {
            ModelState.AddModelError(nameof(LopHocPhan.MaLopHocPhan),
                $"Mã lớp học phần \"{lopHocPhan.MaLopHocPhan.Trim()}\" đã tồn tại");
        }

        if (lopHocPhan.HocPhanId > 0 && !await _hocPhanService.ExistsAsync(lopHocPhan.HocPhanId))
        {
            ModelState.AddModelError(nameof(LopHocPhan.HocPhanId), "Vui lòng chọn học phần hợp lệ");
        }

        if (lopHocPhan.NamHocId > 0 && await _namHocService.GetNamHocByIdAsync(lopHocPhan.NamHocId) == null)
        {
            ModelState.AddModelError(nameof(LopHocPhan.NamHocId), "Vui lòng chọn năm học hợp lệ");
        }
    }

    // Dropdown học phần / năm học / học kỳ cho form Thêm, Sửa
    private async Task LoadDanhMuc(LopHocPhan lopHocPhan)
    {
        var hocPhans = await _hocPhanService.GetAllHocPhanAsync();
        ViewData["HocPhanList"] = new SelectList(
            hocPhans.Select(h => new
            {
                h.Id,
                Ten = $"{h.MaHocPhan} – {h.TenHocPhan} ({h.SoTinChi} TC, {h.Khoa?.TenKhoa})"
            }),
            "Id", "Ten", lopHocPhan.HocPhanId);

        var namHocs = await _namHocService.GetAllNamHocAsync();
        ViewData["NamHocList"] = new SelectList(
            namHocs.Select(n => new
            {
                n.Id,
                Ten = n.LaNamHienTai ? $"{n.TenNamHoc} (hiện tại)" : n.TenNamHoc
            }),
            "Id", "Ten", lopHocPhan.NamHocId);

        ViewData["HocKyList"] = new SelectList(
            LopHocPhanLabel.TatCaHocKy.Select(k => new { Id = k, Ten = LopHocPhanLabel.TenHocKy(k) }),
            "Id", "Ten", lopHocPhan.HocKy);
    }

    #region CALL API

    public async Task<IActionResult> GetAllLopHocPhan()
    {
        var data = (await _lopHocPhanService.GetAllLopHocPhanAsync())
            .Select(l => new
            {
                l.Id,
                l.MaLopHocPhan,
                l.TenLopHocPhan,
                l.MaHocPhan,
                l.TenHocPhan,
                l.TenMonHoc,
                l.TenKhoa,
                l.SoTinChi,
                l.NamHocId,
                l.MaNamHoc,
                l.NamHienTai,
                l.HocKy,
                TenHocKy = LopHocPhanLabel.TenHocKy(l.HocKy),
                l.SiSoToiDa,
                l.SoSinhVien,
                l.SoGiaoVien,
                l.GiaoVienPhuTrach,
                l.GhiChu
            });
        return Json(new { data });
    }

    // Ứng viên để phân công: giảng viên chưa có trong lớp học phần
    public async Task<IActionResult> GetGiaoVienNgoaiLop(int? lopHocPhanId)
    {
        if (lopHocPhanId == null || lopHocPhanId <= 0)
        {
            return Json(new { data = Array.Empty<object>() });
        }

        var data = (await _lopHocPhanService.GetGiaoVienNgoaiLopAsync(lopHocPhanId.Value))
            .Select(g => new
            {
                g.Id,
                g.MaGiaoVien,
                g.HoTen,
                g.Email,
                g.BoMonId,
                g.TenBoMon,
                g.KhoaId,
                g.TenKhoa,
                g.SoLopHocPhan
            });
        return Json(new { data });
    }

    // Ứng viên để phân vào lớp học phần: sinh viên chưa có trong lớp
    public async Task<IActionResult> GetSinhVienNgoaiLop(int? lopHocPhanId)
    {
        if (lopHocPhanId == null || lopHocPhanId <= 0)
        {
            return Json(new { data = Array.Empty<object>() });
        }

        var data = (await _lopHocPhanService.GetSinhVienNgoaiLopAsync(lopHocPhanId.Value))
            .Select(s => new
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
    [ValidateAntiForgeryToken] // token gửi qua header "RequestVerificationToken" từ lophocphan.js
    public async Task<IActionResult> DeleteLopHocPhan(int? id)
    {
        if (id == null || id == 0)
        {
            return Json(new { success = false, message = "id không hợp lệ" });
        }

        var (success, message) = await _lopHocPhanService.DeleteLopHocPhanAsync(id.Value);
        return Json(new { success, message });
    }

    #endregion
}
