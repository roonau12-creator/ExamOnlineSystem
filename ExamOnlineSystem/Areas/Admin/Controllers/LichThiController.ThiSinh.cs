using ClosedXML.Excel;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Trạng thái lịch thi (nháp, công bố, hủy), phòng và danh sách thí sinh
public partial class LichThiController
{
    // POST: công bố lịch nháp - kiểm tra lại đề, giờ, trùng lịch và sức chứa tại thời điểm công bố
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public Task<IActionResult> CongBo(int id) => ThaoTacAsync(id, async lt =>
    {
        if (lt.TinhTrang != TinhTrangLichThi.Nhap)
        {
            return (false, "Chỉ công bố được lịch thi đang ở trạng thái Nháp");
        }
        var loi = new List<string>();
        var lopIds = lt.LichThiLops.Select(x => x.LopId).ToList();
        var phongIds = lt.PhongLichThis.Select(x => x.PhongThiId).ToList();
        if (lt.DeThi?.DaPhatHanh != true)
        {
            loi.Add("Đề thi chưa được phát hành");
        }
        if (lt.ThoiGianKetThuc <= DateTime.UtcNow)
        {
            loi.Add("Giờ thi đã qua, hãy đặt lại thời gian");
        }
        loi.AddRange((await _lichThiService.GetLichTrungGioAsync(lopIds, lt.ThoiGianBatDau, lt.ThoiGianKetThuc, id))
            .Select(t => $"Lớp {t.TenLop} bị trùng giờ với lịch thi \"{t.TenLichThi}\""));
        loi.AddRange((await _lichThiService.GetXungDotAsync(id, lopIds, phongIds, lt.ThoiGianBatDau, lt.ThoiGianKetThuc))
            .Select(x => x.ThongBao));
        if (phongIds.Count > 0)
        {
            var sucChua = (await _lichThiService.PhongCuaLichAsync(id)).Sum(p => p.SucChua);
            var soThiSinh = await _lichThiService.DemThiSinhAsync(id, lopIds);
            if (sucChua < soThiSinh)
            {
                loi.Add($"Các phòng chỉ chứa {sucChua} người, có {soThiSinh} thí sinh");
            }
        }
        if (loi.Count > 0)
        {
            return (false, "Chưa công bố được: " + string.Join(". ", loi));
        }
        await _lichThiService.DoiTinhTrangAsync(id, TinhTrangLichThi.CongBo, null);
        return (true, $"Đã công bố lịch thi \"{lt.TenLichThi}\". Thí sinh đã xem được");
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public Task<IActionResult> ChuyenVeNhap(int id) => ThaoTacAsync(id, async lt =>
    {
        if (TrangThaiCua(lt) != TrangThaiLichThi.SapDienRa || await _lichThiService.DaCoNguoiThiAsync(id))
        {
            return (false, "Chỉ chuyển về nháp được lịch thi đã công bố mà chưa diễn ra");
        }
        await _lichThiService.DoiTinhTrangAsync(id, TinhTrangLichThi.Nhap, null);
        return (true, "Đã chuyển về nháp. Thí sinh không còn thấy lịch thi này");
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public Task<IActionResult> Huy(int id, string? lyDo) => ThaoTacAsync(id, async lt =>
    {
        var trangThai = TrangThaiCua(lt);
        if (trangThai != TrangThaiLichThi.SapDienRa && trangThai != TrangThaiLichThi.DangDienRa)
        {
            return (false, "Chỉ hủy được lịch thi đã công bố và chưa kết thúc (lịch nháp thì xóa)");
        }
        if (await _lichThiService.DaCoNguoiThiAsync(id))
        {
            return (false, "Đã có thí sinh vào thi nên không hủy được");
        }
        lyDo = lyDo?.Trim();
        if (string.IsNullOrEmpty(lyDo) || lyDo.Length > 500)
        {
            return (false, "Vui lòng nhập lý do hủy (tối đa 500 ký tự)");
        }
        await _lichThiService.DoiTinhTrangAsync(id, TinhTrangLichThi.DaHuy, lyDo);
        return (true, $"Đã hủy lịch thi \"{lt.TenLichThi}\"");
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public Task<IActionResult> KhoiPhuc(int id) => ThaoTacAsync(id, async lt =>
    {
        if (lt.TinhTrang != TinhTrangLichThi.DaHuy)
        {
            return (false, "Lịch thi này không ở trạng thái Đã hủy");
        }
        await _lichThiService.DoiTinhTrangAsync(id, TinhTrangLichThi.Nhap, null);
        return (true, "Đã khôi phục về nháp. Kiểm tra lại thời gian rồi công bố");
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public Task<IActionResult> ChiaPhong(int id, bool chiaDeu) => ThaoTacAsync(id, async lt =>
    {
        if (await LoiKhongSuaDuocAsync(lt) is { } loi)
        {
            return (false, loi);
        }
        if (await _lichThiService.DaCoNguoiThiAsync(id))
        {
            return (false, "Đã có thí sinh vào thi nên không chia lại phòng");
        }
        var (soThiSinh, chuaCoPhong) = await _lichThiService.ChiaPhongAsync(id, chiaDeu);
        return chuaCoPhong > 0
            ? (false, $"Đã đánh số báo danh {soThiSinh} thí sinh, nhưng còn {chuaCoPhong} người chưa có phòng do thiếu chỗ")
            : (true, $"Đã đánh số báo danh{(lt.PhongLichThis.Count > 0 ? " và chia phòng" : "")} cho {soThiSinh} thí sinh");
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public Task<IActionResult> ThemThiSinh(int id, string? maSinhVien) => ThaoTacAsync(id, async lt =>
    {
        if (await LoiKhongSuaDuocAsync(lt) is { } loi)
        {
            return (false, loi);
        }
        return string.IsNullOrWhiteSpace(maSinhVien)
            ? (false, "Vui lòng nhập mã sinh viên")
            : await _lichThiService.ThemThiSinhAsync(id, maSinhVien);
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public Task<IActionResult> BoThiSinh(int id, int duThiId, string? lyDo) => ThaoTacAsync(id, async lt =>
        await LoiKhongSuaDuocAsync(lt) is { } loi
            ? (false, loi)
            : await _lichThiService.BoThiSinhAsync(id, duThiId, lyDo));

    // GET: /Admin/LichThi/XuatDanhSach/5 - danh sách thí sinh theo phòng, có cột ký tên
    public async Task<IActionResult> XuatDanhSach(int id)
    {
        var lt = await _lichThiService.GetLichThiByIdAsync(id);
        if (lt == null)
        {
            return NotFound();
        }
        if (!await _lichThiService.DuocXemLichThiAsync(User, id))
        {
            return Forbid();
        }

        var thiSinh = (await _lichThiService.GetSinhVienDuThiByLichThiAsync(id))
            .OrderBy(x => x.SoBaoDanh ?? int.MaxValue)
            .ThenBy(x => x.SinhVien!.MaSinhVien)
            .ToList();
        var phong = await _lichThiService.PhongCuaLichAsync(id);
        var giamThi = await _lichThiService.GetGiamThiAsync(id);
        var item = (await _lichThiService.GetAllLichThiAsync()).First(x => x.Id == id);

        using var workbook = new XLWorkbook();
        foreach (var p in phong)
        {
            var ds = thiSinh.Where(x => x.PhongThiId == p.Id).ToList();
            var tenGiamThi = giamThi.Where(g => g.PhongThiId == p.Id).Select(g => g.HoTen);
            ThemTrang(workbook, p.MaPhong, lt, item.TenMonHoc,
                $"{p.MaPhong} – {p.TenPhong}" + (p.DiaDiem == null ? "" : $" ({p.DiaDiem})"), tenGiamThi, ds);
        }
        var chuaCoPhong = thiSinh.Where(x => x.PhongThiId == null).ToList();
        if (phong.Count == 0 || chuaCoPhong.Count > 0)
        {
            ThemTrang(workbook, phong.Count == 0 ? "Danh sách" : "Chưa xếp phòng", lt, item.TenMonHoc,
                phong.Count == 0 ? null : "Chưa xếp phòng", giamThi.Select(g => g.HoTen), chuaCoPhong);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"DanhSachThi_{id}.xlsx");
    }

    private static void ThemTrang(XLWorkbook workbook, string tenTrang, LichThi lt, string tenMonHoc, string? tenPhong,
        IEnumerable<string> giamThi, List<SinhVienDuThi> thiSinh)
    {
        // Tên trang tính: tối đa 31 ký tự, không chứa : \ / ? * [ ], không trùng
        var ten = new string(tenTrang.Select(c => ":\\/?*[]'".Contains(c) ? '-' : c).ToArray());
        ten = ten.Length > 28 ? ten[..28] : ten;
        var goc = ten;
        for (var i = 2; workbook.Worksheets.Any(w => string.Equals(w.Name, ten, StringComparison.OrdinalIgnoreCase)); i++)
        {
            ten = $"{goc} {i}";
        }
        var ws = workbook.Worksheets.Add(ten);

        var batDau = lt.ThoiGianBatDau.ToLocalTime();
        var ketThuc = lt.ThoiGianKetThuc.ToLocalTime();
        string[] tieuDe =
        {
            "DANH SÁCH THÍ SINH DỰ THI",
            $"Lịch thi: {lt.TenLichThi}",
            $"Môn thi: {tenMonHoc}",
            $"Thời gian: {batDau:dd/MM/yyyy HH:mm} – {ketThuc:HH:mm}" + (lt.CaThi == null ? "" : $" ({lt.CaThi.TenCa})"),
            $"Phòng thi: {tenPhong ?? "—"}    Số thí sinh: {thiSinh.Count}",
            $"Giám thị: {string.Join(", ", giamThi)}"
        };
        for (var i = 0; i < tieuDe.Length; i++)
        {
            // SetValue ghi dạng chữ, tên bắt đầu bằng "=" không thành công thức
            ws.Cell(i + 1, 1).SetValue(tieuDe[i]);
            ws.Range(i + 1, 1, i + 1, 8).Merge();
        }
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        string[] cot = { "STT", "Số báo danh", "Mã sinh viên", "Họ tên", "Ngày sinh", "Lớp", "Ký tên", "Ghi chú" };
        var dauBang = tieuDe.Length + 2;
        for (var c = 0; c < cot.Length; c++)
        {
            ws.Cell(dauBang, c + 1).SetValue(cot[c]);
        }
        ws.Range(dauBang, 1, dauBang, cot.Length).Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.LightGray);
        for (var i = 0; i < thiSinh.Count; i++)
        {
            var x = thiSinh[i];
            var dong = dauBang + 1 + i;
            ws.Cell(dong, 1).SetValue(i + 1);
            ws.Cell(dong, 2).SetValue(x.SoBaoDanh?.ToString("000") ?? "");
            ws.Cell(dong, 3).SetValue(x.SinhVien!.MaSinhVien);
            ws.Cell(dong, 4).SetValue(x.SinhVien.HoTen);
            ws.Cell(dong, 5).SetValue(x.SinhVien.NgaySinh.ToString("dd/MM/yyyy"));
            ws.Cell(dong, 6).SetValue(x.SinhVien.Lop?.MaLop ?? "");
            ws.Row(dong).Height = 22;
        }
        var bang = ws.Range(dauBang, 1, dauBang + thiSinh.Count, cot.Length);
        bang.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorder(XLBorderStyleValues.Thin);
        bang.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);

        double[] rong = { 6, 13, 15, 28, 12, 12, 18, 14 };
        for (var c = 0; c < rong.Length; c++)
        {
            ws.Column(c + 1).Width = rong[c];
        }
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(dauBang, dauBang);
    }

    // Khung chung cho các thao tác trên trang Chi tiết: tìm lịch, kiểm tra người phụ trách, báo kết quả
    private async Task<IActionResult> ThaoTacAsync(int id, Func<LichThi, Task<(bool Success, string Message)>> thaoTac)
    {
        var lt = await _lichThiService.GetLichThiByIdAsync(id);
        if (lt == null)
        {
            return NotFound();
        }
        var (success, message) = await LaNguoiPhuTrachAsync(lt)
            ? await thaoTac(lt)
            : (false, "Bạn chỉ được thao tác trên lịch thi do mình phụ trách");
        TempData[success ? "success" : "error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<bool> LaNguoiPhuTrachAsync(LichThi lt)
    {
        if (!User.CoQuyen(Quyen.LichThiQuanLy))
        {
            return false;
        }
        if (User.QuanLyMoiDeThi())
        {
            return true;
        }
        var gv = await GiaoVienHienTaiAsync();
        return gv != null && gv.Id == lt.GiaoVienId;
    }
}
