using ExamOnlineSystem.Business.Service;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Tạo đề tự động từ ngân hàng câu hỏi theo ma trận chủ đề × mức độ khó
public partial class DeThiController
{
    // GET: /Admin/DeThi/TaoTuDong
    public async Task<IActionResult> TaoTuDong()
    {
        var vm = new TaoDeTuDongVM();
        await LoadDropdownsTuDongAsync(vm);
        return View(vm);
    }

    // GET: /Admin/DeThi/MaTran?monHocId=1&loaiDe=1 - số câu rút được ở từng chủ đề và mức độ (Ajax)
    public async Task<IActionResult> MaTran(int monHocId, int loaiDe)
    {
        var ungVien = await CauRutDuocAsync(monHocId, loaiDe);
        var mucDos = (await _mucDoService.LayDanhSachAsync()).TatCa;
        var chuDe = (await _danhMucCauHoiService.GetDanhMucTreeAsync())
            .Where(n => n.DanhMuc.MonHocId == monHocId)
            .Select(n => (Id: (int?)n.DanhMuc.Id, Ten: n.DanhMuc.TenDanhMuc, n.Cap))
            .Prepend((Id: null, Ten: "Mọi chủ đề", Cap: 1));

        var hang = chuDe.Select(c =>
            {
                var cacCau = ungVien.Where(u => c.Id == null || u.Cau.DanhMucIds.Contains(c.Id.Value)).ToList();
                return new
                {
                    danhMucId = c.Id,
                    ten = c.Ten,
                    cap = c.Cap,
                    tongCo = cacCau.Count,
                    co = mucDos.Select(m => cacCau.Count(u => u.Cau.MucDo == m.Id)).ToList()
                };
            })
            .Where(h => h.tongCo > 0)
            .ToList();

        return Json(new
        {
            mucDos = mucDos.Select(m => new { id = m.Id, ten = m.TenMucDo, mau = m.MauSac, heSo = m.HeSoDiem }),
            hang
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoTuDong(TaoDeTuDongVM vm)
    {
        vm.MaDeThi = vm.MaDeThi?.Trim() ?? string.Empty;
        vm.TenDeThi = vm.TenDeThi?.Trim() ?? string.Empty;
        vm.O = vm.O.Where(o => o.SoCau != 0).ToList();

        var monHocs = await _danhMucCauHoiService.GetAllMonHocAsync();
        if (vm.MonHocId > 0 && monHocs.All(m => m.Id != vm.MonHocId))
        {
            ModelState.AddModelError(nameof(vm.MonHocId), "Môn học không tồn tại");
        }
        var giaoVienId = await XacDinhGiaoVienAsync(vm.GiaoVienId);

        var chuDe = (await _danhMucCauHoiService.GetDanhMucTreeAsync())
            .Where(n => n.DanhMuc.MonHocId == vm.MonHocId)
            .ToDictionary(n => n.DanhMuc.Id, n => n.DuongDanDayDu);
        var mucDos = await _mucDoService.LayDanhSachAsync();
        var tongSoCau = vm.O.Sum(o => (long)o.SoCau);
        if (vm.O.Count == 0)
        {
            ModelState.AddModelError(nameof(vm.O), "Vui lòng nhập số câu cần rút vào ít nhất một ô của ma trận đề");
        }
        else if (vm.O.Any(o => o.SoCau < 0) || tongSoCau > TaoDeTuDongVM.SoCauToiDa)
        {
            ModelState.AddModelError(nameof(vm.O), $"Số câu không được âm và tổng không quá {TaoDeTuDongVM.SoCauToiDa}");
        }
        else if (vm.O.Any(o => (o.DanhMucId != null && !chuDe.ContainsKey(o.DanhMucId.Value))
                               || (o.MucDo != null && mucDos.TatCa.All(m => m.Id != o.MucDo))))
        {
            ModelState.AddModelError(nameof(vm.O), "Ma trận có chủ đề hoặc mức độ không thuộc môn học này");
        }
        else if (vm.TongDiem * 100 < tongSoCau)
        {
            ModelState.AddModelError(nameof(vm.TongDiem), $"Tổng điểm quá nhỏ để chia cho {tongSoCau} câu");
        }

        // Mã đề: một đề dùng đúng mã nhập; nhiều đề thêm số thứ tự, bỏ qua mã đã có
        var maMoi = new List<string>();
        if (ModelState.IsValid)
        {
            var daCo = await _deThiService.GetAllMaDeThiAsync();
            if (vm.SoDe == 1)
            {
                if (await _deThiService.MaDeThiExistsAsync(vm.MaDeThi))
                {
                    ModelState.AddModelError(nameof(vm.MaDeThi), $"Mã đề thi \"{vm.MaDeThi}\" đã tồn tại");
                }
                maMoi.Add(vm.MaDeThi);
            }
            else
            {
                for (var so = 1; maMoi.Count < vm.SoDe; so++)
                {
                    var ma = $"{vm.MaDeThi}-{so}";
                    if (!daCo.Contains(ma.ToLowerInvariant()))
                    {
                        maMoi.Add(ma);
                    }
                }
                if (maMoi.Any(m => m.Length > 50))
                {
                    ModelState.AddModelError(nameof(vm.MaDeThi), "Mã đề sinh ra dài quá 50 ký tự, hãy rút ngắn mã");
                }
            }
        }

        var deMoi = new List<(DeThi DeThi, List<CauHoiDeThi> CauHois)>();
        if (ModelState.IsValid && giaoVienId != null)
        {
            var ungVien = await CauRutDuocAsync(vm.MonHocId, vm.LoaiDeThi);
            var thongTin = ungVien.ToDictionary(u => u.Cau.Id, u => u.ThongTin);
            var cauUngVien = ungVien.Select(u => u.Cau).ToList();
            // Ô cụ thể hơn đứng trước, để thông báo thiếu câu chỉ vào ô tổng quát
            var nhoms = vm.O
                .OrderBy(o => (o.DanhMucId == null ? 2 : 0) + (o.MucDo == null ? 1 : 0))
                .Select(o => new NhomCau(o.DanhMucId, o.MucDo, o.SoCau))
                .ToList();
            var dapAns = await _cauHoiService.GetDapAnsTheoCauHoiAsync(cauUngVien.Select(c => c.Id));

            for (var i = 0; i < vm.SoDe; i++)
            {
                var (chon, thieu) = SinhDeTuDong.ChonCau(cauUngVien, nhoms, Random.Shared);
                if (thieu.Any(t => t > 0))
                {
                    for (var n = 0; n < nhoms.Count; n++)
                    {
                        if (thieu[n] > 0)
                        {
                            var ten = nhoms[n].DanhMucId is { } dm ? chuDe[dm] : "Mọi chủ đề";
                            var muc = nhoms[n].MucDo is { } md ? mucDos.Ten(md) : "mức bất kỳ";
                            ModelState.AddModelError(nameof(vm.O),
                                $"{ten} – {muc}: cần {nhoms[n].SoCau} câu, thiếu {thieu[n]} câu (câu đã dùng ở ô khác không tính lại)");
                        }
                    }
                    break;
                }

                // Câu tự luận luôn xếp sau phần chấm tự động
                var thuTu = chon.SelectMany((ids, n) => ids.Select(id => (Cau: thongTin[id], Nhom: n)));
                var sapXep = (vm.TronCauHoi
                        ? thuTu.OrderBy(x => x.Cau.LoaiCauHoi == LoaiCauHoiMa.TuLuan).ThenBy(_ => Random.Shared.Next())
                        : thuTu.OrderBy(x => x.Cau.LoaiCauHoi == LoaiCauHoiMa.TuLuan).ThenBy(x => x.Nhom)
                            .ThenBy(x => mucDos.Bac(x.Cau.MucDo)).ThenBy(x => x.Cau.Id))
                    .Select(x => x.Cau)
                    .ToList();

                var trongSo = sapXep.Select(c => vm.CachChiaDiem switch
                {
                    CachChiaDiem.TheoMucDo =>
                        (decimal)(mucDos.TatCa.FirstOrDefault(m => m.Id == c.MucDo)?.HeSoDiem ?? 1),
                    CachChiaDiem.TheoCauHoi => (decimal)c.DiemMacDinh,
                    _ => 1m
                }).ToList();
                var diem = ChiaDiem.TheoTrongSo(trongSo, (decimal)Math.Round(vm.TongDiem, 2));
                if (diem.Any(d => d <= 0))
                {
                    ModelState.AddModelError(nameof(vm.TongDiem),
                        "Tổng điểm quá nhỏ: có câu được 0 điểm. Hãy tăng tổng điểm hoặc chọn cách chia đều");
                    break;
                }

                deMoi.Add((new DeThi
                {
                    MaDeThi = maMoi[i],
                    TenDeThi = vm.SoDe == 1 ? vm.TenDeThi : $"{vm.TenDeThi} (mã đề {maMoi[i]})",
                    MonHocId = vm.MonHocId,
                    GiaoVienId = giaoVienId.Value,
                    ThoiLuong = vm.ThoiLuong,
                    TongDiem = Math.Round(vm.TongDiem, 2),
                    LoaiDeThi = vm.LoaiDeThi
                }, sapXep.Select((c, k) => new CauHoiDeThi
                {
                    CauHoiId = c.Id,
                    Diem = (double)diem[k],
                    // Câu đúng/sai giữ thứ tự Đúng, Sai
                    ThuTuDapAn = vm.TronDapAn && c.LoaiCauHoi == LoaiCauHoiMa.TracNghiem
                        ? ThuTuDapAnHelper.Tron(ThuTuDapAnHelper.SapXep(dapAns[c.Id], null))
                        : null
                }).ToList()));
            }
        }

        if (ModelState.IsValid && giaoVienId != null)
        {
            try
            {
                await _deThiService.ImportDeThiAsync(deMoi);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(nameof(vm.MaDeThi), "Mã đề vừa bị trùng do có người khác tạo cùng lúc, vui lòng thử lại");
                await LoadDropdownsTuDongAsync(vm);
                return View(vm);
            }

            var soCau = deMoi[0].CauHois.Count;
            if (deMoi.Count == 1)
            {
                TempData["success"] = $"Đã tạo đề {maMoi[0]} ({soCau} câu). Đề đang là bản nháp: hãy xem trước rồi phát hành.";
                return RedirectToAction(nameof(Details), new { id = deMoi[0].DeThi.Id });
            }
            TempData["success"] = $"Đã tạo {deMoi.Count} mã đề, mỗi đề {soCau} câu: {string.Join(", ", maMoi)}";
            return RedirectToAction(nameof(Index));
        }

        await LoadDropdownsTuDongAsync(vm);
        return View(vm);
    }

    // Câu của môn dùng được cho loại đề: câu chấm tự động phải có ít nhất 2 đáp án và có đáp án đúng
    private async Task<List<(CauUngVien Cau, CauHoiChonVaoDeVM ThongTin)>> CauRutDuocAsync(int monHocId, int loaiDe)
    {
        var cauHois = (await _deThiService.GetCauHoiTheoMonHocAsync(monHocId))
            .Where(c => LoaiCauHoiMa.PhuHopDeThi(loaiDe, c.LoaiCauHoi))
            .ToList();
        var dapAns = await _cauHoiService.GetDapAnsTheoCauHoiAsync(cauHois.Select(c => c.Id));
        var cay = (await _danhMucCauHoiService.GetDanhMucTreeAsync()).ToDictionary(n => n.DanhMuc.Id);

        return cauHois
            .Where(c => c.LoaiCauHoi == LoaiCauHoiMa.TuLuan
                        || (c.SoDapAn >= 2 && dapAns.TryGetValue(c.Id, out var ds) && ds.Any(d => d.DapAnDung)))
            .Select(c =>
            {
                var danhMucIds = cay.TryGetValue(c.DanhMucCauHoiId, out var node)
                    ? node.ToTien.Select(t => t.Id).Append(c.DanhMucCauHoiId).ToHashSet()
                    : new HashSet<int> { c.DanhMucCauHoiId };
                return (new CauUngVien(c.Id, danhMucIds, c.MucDo), c);
            })
            .ToList();
    }

    private Task LoadDropdownsTuDongAsync(TaoDeTuDongVM vm) =>
        LoadDropdowns(new DeThiFormVM { MonHocId = vm.MonHocId, GiaoVienId = vm.GiaoVienId });
}
