using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Tra cứu kết quả trên mọi lịch thi được xem, và xuất Excel / PDF
public partial class KetQuaThiController
{
    // GET: /Admin/KetQuaThi/TraCuu?TuKhoa=...
    public async Task<IActionResult> TraCuu(BoLocKetQua loc)
    {
        var (dong, tongSo) = await _ketQuaThiService.TraCuuAsync(loc, await _lichThiService.LichThiDuocXemAsync(User),
            sinhVienId: null, chiDaCongBo: false, TraCuuVM.SoDongToiDa);
        ViewData["Lops"] = await _lichThiService.GetLopChoLichThiAsync();
        ViewData["MonHocs"] = await _danhMucCauHoiService.GetAllMonHocAsync();
        return View(new TraCuuVM { Loc = loc, Dong = dong, TongSo = tongSo });
    }

    [Authorize(Policy = Quyen.KetQuaBaiLam)]
    public Task<IActionResult> TraCuuExcel(BoLocKetQua loc) => XuatTraCuuAsync(loc, pdf: false);

    [Authorize(Policy = Quyen.KetQuaBaiLam)]
    public Task<IActionResult> TraCuuPdf(BoLocKetQua loc) => XuatTraCuuAsync(loc, pdf: true);

    // GET: /Admin/KetQuaThi/XuatExcel/5, XuatPdf/5 - Bảng điểm của một lịch thi
    [Authorize(Policy = Quyen.KetQuaBaiLam)]
    public Task<IActionResult> XuatExcel(int id) => XuatLichThiAsync(id, pdf: false);

    [Authorize(Policy = Quyen.KetQuaBaiLam)]
    public Task<IActionResult> XuatPdf(int id) => XuatLichThiAsync(id, pdf: true);

    private async Task<IActionResult> XuatTraCuuAsync(BoLocKetQua loc, bool pdf)
    {
        var (dong, _) = await _ketQuaThiService.TraCuuAsync(loc, await _lichThiService.LichThiDuocXemAsync(User),
            sinhVienId: null, chiDaCongBo: false);
        if (pdf && dong.Count > SoDongPdfToiDa)
        {
            TempData["error"] = $"Có {dong.Count} dòng, quá nhiều cho file PDF (tối đa {SoDongPdfToiDa}). " +
                                "Hãy lọc hẹp hơn hoặc xuất Excel.";
            return RedirectToAction(nameof(TraCuu), loc);
        }
        var bc = BaoCaoKetQua.TraCuu(dong, await MoTaLocAsync(loc));
        return TraFile(bc, pdf, $"KetQuaThi_{DateTime.Now:yyyyMMdd_HHmm}");
    }

    private async Task<IActionResult> XuatLichThiAsync(int id, bool pdf)
    {
        if (!await _lichThiService.DuocXemLichThiAsync(User, id))
        {
            return Forbid();
        }
        var vm = await _ketQuaThiService.GetKetQuaByLichThiAsync(id);
        if (vm == null)
        {
            return NotFound();
        }
        var thongKe = await _ketQuaThiService.GetThongKeCauAsync(
            vm.SinhViens.Where(s => s.LanThiId != null).Select(s => s.LanThiId!.Value));
        var daXacNhan = (await _chamThiService.GetLichAsync(id))?.NgayXacNhan != null;
        return TraFile(BaoCaoKetQua.LichThi(vm, thongKe, daXacNhan), pdf,
            $"BangDiem_{vm.TongHop.MaDeThi}_{vm.TongHop.ThoiGianBatDau.ToLocalTime():yyyyMMdd}");
    }

    private const int SoDongPdfToiDa = 3000;

    private FileContentResult TraFile(BaoCaoBang bc, bool pdf, string ten) => pdf
        ? File(bc.Pdf(), BaoCaoBang.LoaiPdf, ten + ".pdf")
        : File(bc.Excel(), BaoCaoBang.LoaiExcel, ten + ".xlsx");

    // Dòng mô tả điều kiện lọc ghi trên đầu file
    private async Task<string> MoTaLocAsync(BoLocKetQua loc)
    {
        var ds = new List<string>();
        if (!string.IsNullOrWhiteSpace(loc.TuKhoa)) ds.Add($"Từ khóa: {loc.TuKhoa.Trim()}");
        if (loc.LopId != null &&
            (await _lichThiService.GetLopChoLichThiAsync()).FirstOrDefault(l => l.Id == loc.LopId) is { } lop)
            ds.Add($"Lớp: {lop.MaLop}");
        if (loc.MonHocId != null &&
            (await _danhMucCauHoiService.GetAllMonHocAsync()).FirstOrDefault(m => m.Id == loc.MonHocId) is { } mon)
            ds.Add($"Môn: {mon.TenMonHoc}");
        if (loc.KetQua == BoLocKetQua.Dat) ds.Add("Kết quả: đạt");
        if (loc.KetQua == BoLocKetQua.KhongDat) ds.Add("Kết quả: không đạt");
        if (loc.KetQua == BoLocKetQua.ChuaCoDiem) ds.Add("Kết quả: chưa có điểm");
        if (loc.TuNgay != null) ds.Add($"Từ ngày {loc.TuNgay:dd/MM/yyyy}");
        if (loc.DenNgay != null) ds.Add($"Đến ngày {loc.DenNgay:dd/MM/yyyy}");
        return ds.Count == 0 ? "Tất cả kết quả" : string.Join(" | ", ds);
    }
}
