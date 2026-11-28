using System.Text.Json;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Quy trình phúc khảo: sinh viên gửi → giám khảo tiếp nhận → đề xuất → người khác phê duyệt (điểm đổi ở bước này).
// Mỗi bước chuyển trạng thái bằng một lệnh cập nhật có điều kiện nên hai người bấm cùng lúc chỉ một người được
public partial class ChamThiService
{
    private const int KyTuGhiChuToiDa = 1000;

    public async Task<List<DonPhucKhaoItemVM>> GetDonPhucKhaoAsync(HashSet<int>? chiLich)
    {
        var q = _context.PhucKhaos.AsQueryable();
        if (chiLich != null)
        {
            var ids = chiLich.ToList();
            q = q.Where(p => ids.Contains(p.LanThi!.SinhVienDuThi!.LichThiId));
        }
        var ds = await q
            .OrderBy(p => p.NgayGui)
            .Select(p => new DonPhucKhaoItemVM
            {
                Id = p.Id,
                LichThiId = p.LanThi!.SinhVienDuThi!.LichThiId,
                TenLichThi = p.LanThi.SinhVienDuThi.LichThi!.TenLichThi,
                TenMonHoc = p.LanThi.SinhVienDuThi.LichThi.DeThi!.MonHoc.TenMonHoc,
                MaSinhVien = p.LanThi.SinhVienDuThi.SinhVien!.MaSinhVien,
                HoTen = p.LanThi.SinhVienDuThi.SinhVien.HoTen,
                LanThu = p.LanThi.LanThu,
                NgayGui = p.NgayGui,
                TrangThai = p.TrangThai,
                NguoiTiepNhanId = p.NguoiTiepNhanId,
                TenNguoiTiepNhan = p.TenNguoiTiepNhan,
                DiemTruoc = p.DiemTruoc,
                DiemSau = p.DiemSau
            })
            .AsNoTracking()
            .ToListAsync();
        foreach (var d in ds)
        {
            d.NgayGui = Utc(d.NgayGui);
        }
        return ds;
    }

    public async Task<int?> GetLichThiCuaDonAsync(int phucKhaoId) =>
        await _context.PhucKhaos
            .Where(p => p.Id == phucKhaoId)
            .Select(p => (int?)p.LanThi!.SinhVienDuThi!.LichThiId)
            .FirstOrDefaultAsync();

    public async Task<ChiTietPhucKhaoVM?> GetDonAsync(int phucKhaoId)
    {
        var don = await _context.PhucKhaos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == phucKhaoId);
        if (don == null)
        {
            return null;
        }
        var bai = (await _ketQuaThiService.GetBaiThiAsync(don.LanThiId))!;
        return new ChiTietPhucKhaoVM
        {
            Don = don,
            Bai = bai,
            LichThiId = bai.LichThiId,
            NgayXacNhan = Utc(await _context.LichThis
                .Where(l => l.Id == bai.LichThiId)
                .Select(l => l.NgayXacNhanKetQua)
                .FirstOrDefaultAsync()),
            DeXuat = DocDeXuat(don.DeXuatJson),
            CacBuoc = await _context.PhucKhaoBuocs
                .Where(b => b.PhucKhaoId == phucKhaoId)
                .OrderBy(b => b.ThoiDiem).ThenBy(b => b.Id)
                .AsNoTracking()
                .ToListAsync()
        };
    }

    public async Task<(bool Success, string Message)> TiepNhanAsync(int phucKhaoId, string userId, string ten)
    {
        await using var giaoDich = await _context.Database.BeginTransactionAsync();
        var bayGio = DateTime.UtcNow;
        var duoc = await _context.PhucKhaos
            .Where(p => p.Id == phucKhaoId && p.TrangThai == PhucKhao.ChoXuLy)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.TrangThai, PhucKhao.DaTiepNhan)
                .SetProperty(p => p.NguoiTiepNhanId, userId)
                .SetProperty(p => p.TenNguoiTiepNhan, ten)
                .SetProperty(p => p.NgayTiepNhan, bayGio));
        if (duoc == 0)
        {
            return (false, "Đơn này không còn chờ tiếp nhận (có thể người khác vừa nhận)");
        }
        await GhiBuocAsync(phucKhaoId, PhucKhaoBuoc.TiepNhan, ten, null);
        await giaoDich.CommitAsync();
        return (true, "Đã tiếp nhận đơn. Xem lại bài rồi gửi đề xuất để phê duyệt");
    }

    public async Task<(bool Success, string Message)> TraDonAsync(int phucKhaoId, string userId, string ten,
        bool laNguoiDuyet, string? ghiChu)
    {
        ghiChu = GonGhiChu(ghiChu);
        await using var giaoDich = await _context.Database.BeginTransactionAsync();
        var duoc = await _context.PhucKhaos
            .Where(p => p.Id == phucKhaoId && p.TrangThai == PhucKhao.DaTiepNhan &&
                        (laNguoiDuyet || p.NguoiTiepNhanId == userId))
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.TrangThai, PhucKhao.ChoXuLy)
                .SetProperty(p => p.NguoiTiepNhanId, (string?)null)
                .SetProperty(p => p.TenNguoiTiepNhan, (string?)null)
                .SetProperty(p => p.NgayTiepNhan, (DateTime?)null)
                .SetProperty(p => p.DeXuatChapNhan, (bool?)null)
                .SetProperty(p => p.PhanHoiDeXuat, (string?)null)
                .SetProperty(p => p.DeXuatJson, (string?)null)
                .SetProperty(p => p.NgayDeXuat, (DateTime?)null)
                .SetProperty(p => p.GhiChuTraLai, (string?)null));
        if (duoc == 0)
        {
            return (false, "Chỉ trả lại được đơn đang chấm lại, do người đã nhận hoặc người phê duyệt");
        }
        await GhiBuocAsync(phucKhaoId, PhucKhaoBuoc.ThuHoi, ten, ghiChu);
        await giaoDich.CommitAsync();
        return (true, "Đơn đã trở về trạng thái chờ tiếp nhận");
    }

    public async Task<(bool Success, string Message)> DeXuatAsync(int phucKhaoId, string userId, string ten,
        bool chapNhan, IReadOnlyList<ChamCauVM> cacCau, string? phanHoi)
    {
        var don = await _context.PhucKhaos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == phucKhaoId);
        if (don == null || don.TrangThai != PhucKhao.DaTiepNhan || don.NguoiTiepNhanId != userId)
        {
            return (false, "Chỉ người đã tiếp nhận gửi được đề xuất cho đơn đang chấm lại");
        }
        phanHoi = phanHoi?.Trim();
        if (string.IsNullOrEmpty(phanHoi) || phanHoi.Length > KyTuGhiChuToiDa)
        {
            return (false, "Vui lòng nhập phản hồi cho sinh viên (tối đa 1000 ký tự)");
        }

        var deXuat = new List<DeXuatCau>();
        if (chapNhan)
        {
            var (loi, nhap, baiLams) = await DocDiemAsync(don.LanThiId, cacCau);
            if (loi != null)
            {
                return (false, loi);
            }
            foreach (var (cau, diem, nhanXet) in nhap)
            {
                var cu = baiLams.GetValueOrDefault(cau.Id);
                var doiDiem = diem != null && diem != cu?.Diem;
                if (doiDiem || nhanXet != cu?.NhanXet)
                {
                    deXuat.Add(new DeXuatCau(cau.Id, cau.ThuTu, cu?.Diem, doiDiem ? diem : null, nhanXet));
                }
            }
            if (deXuat.All(x => x.DiemMoi == null))
            {
                return (false, "Chưa có điểm nào thay đổi. Sửa điểm, hoặc đề xuất giữ nguyên điểm");
            }
        }

        var bayGio = DateTime.UtcNow;
        var json = deXuat.Count == 0 ? null : JsonSerializer.Serialize(deXuat.OrderBy(x => x.ThuTu));
        await using var giaoDich = await _context.Database.BeginTransactionAsync();
        var duoc = await _context.PhucKhaos
            .Where(p => p.Id == phucKhaoId && p.TrangThai == PhucKhao.DaTiepNhan && p.NguoiTiepNhanId == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.TrangThai, PhucKhao.ChoPheDuyet)
                .SetProperty(p => p.DeXuatChapNhan, chapNhan)
                .SetProperty(p => p.PhanHoiDeXuat, phanHoi)
                .SetProperty(p => p.DeXuatJson, json)
                .SetProperty(p => p.NgayDeXuat, bayGio)
                .SetProperty(p => p.GhiChuTraLai, (string?)null));
        if (duoc == 0)
        {
            return (false, "Đơn vừa đổi trạng thái, vui lòng mở lại");
        }
        await GhiBuocAsync(phucKhaoId, PhucKhaoBuoc.DeXuat, ten,
            (chapNhan ? "Đề xuất điều chỉnh điểm: " : "Đề xuất giữ nguyên điểm: ") + phanHoi);
        await giaoDich.CommitAsync();
        return (true, "Đã gửi đề xuất, chờ phê duyệt. Điểm chưa thay đổi");
    }

    public async Task<(bool Success, string Message)> PheDuyetAsync(int phucKhaoId, string userId, string ten)
    {
        await using var giaoDich = await _context.Database.BeginTransactionAsync();
        var don = await _context.PhucKhaos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == phucKhaoId);
        if (don == null || don.TrangThai != PhucKhao.ChoPheDuyet || don.DeXuatChapNhan == null)
        {
            return (false, "Đơn này không chờ phê duyệt");
        }
        if (don.NguoiTiepNhanId == userId)
        {
            return (false, "Bạn là người đề xuất nên không được tự phê duyệt");
        }
        var chapNhan = don.DeXuatChapNhan.Value;
        var ketQua = chapNhan ? PhucKhao.ChapNhan : PhucKhao.TuChoi;
        var bayGio = DateTime.UtcNow;
        // Giữ chỗ trước khi ghi điểm: người thứ hai bấm cùng lúc không qua được bước này
        var duoc = await _context.PhucKhaos
            .Where(p => p.Id == phucKhaoId && p.TrangThai == PhucKhao.ChoPheDuyet)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.TrangThai, ketQua));
        if (duoc == 0)
        {
            return (false, "Đơn vừa đổi trạng thái, vui lòng mở lại");
        }

        var lan = (await LayLanThiAsync(don.LanThiId))!;
        var diemTruoc = lan.Diem;
        if (chapNhan)
        {
            var deXuat = DocDeXuat(don.DeXuatJson);
            var hienTai = await _context.BaiLams
                .Where(b => b.LanThiId == lan.Id)
                .ToDictionaryAsync(b => b.CauHoiLanThiId, b => new { b.Diem, b.NhanXet });
            if (deXuat.Any(x => x.DiemCu != hienTai.GetValueOrDefault(x.CauHoiLanThiId)?.Diem))
            {
                return (false, "Điểm của bài đã thay đổi sau khi đề xuất. Hãy trả lại để giám khảo đề xuất lại");
            }
            var nhap = deXuat.Select(x => new ChamCauVM
            {
                CauHoiLanThiId = x.CauHoiLanThiId,
                Diem = x.DiemMoi?.ToString(System.Globalization.CultureInfo.InvariantCulture),
                NhanXet = x.NhanXet
            }).ToList();
            // Lịch sử điểm ghi người chấm lại; người duyệt nằm trong các bước của đơn
            var (loi, _) = await ApDiemAsync(lan, nhap, don.PhanHoiDeXuat, true,
                don.NguoiTiepNhanId!, don.TenNguoiTiepNhan!);
            if (loi != null)
            {
                return (false, loi);
            }
            await CapNhatTongDiemAsync(lan);
        }

        var diemSau = lan.Diem;
        await _context.PhucKhaos.Where(p => p.Id == phucKhaoId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.PhanHoi, don.PhanHoiDeXuat)
                .SetProperty(p => p.DiemTruoc, diemTruoc)
                .SetProperty(p => p.DiemSau, diemSau)
                .SetProperty(p => p.TenNguoiXuLy, ten)
                .SetProperty(p => p.NgayXuLy, bayGio));
        await GhiBuocAsync(phucKhaoId, PhucKhaoBuoc.PheDuyet, ten, null);
        await giaoDich.CommitAsync();
        return (true, chapNhan
            ? $"Đã phê duyệt: điểm {diemTruoc:0.##} → {diemSau:0.##}"
            : "Đã phê duyệt giữ nguyên điểm");
    }

    public async Task<(bool Success, string Message)> TraLaiAsync(int phucKhaoId, string userId, string ten,
        string? ghiChu)
    {
        ghiChu = GonGhiChu(ghiChu);
        if (ghiChu == null)
        {
            return (false, "Vui lòng ghi lý do trả lại");
        }
        await using var giaoDich = await _context.Database.BeginTransactionAsync();
        var duoc = await _context.PhucKhaos
            .Where(p => p.Id == phucKhaoId && p.TrangThai == PhucKhao.ChoPheDuyet && p.NguoiTiepNhanId != userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.TrangThai, PhucKhao.DaTiepNhan)
                .SetProperty(p => p.NgayDeXuat, (DateTime?)null)
                .SetProperty(p => p.GhiChuTraLai, ghiChu));
        if (duoc == 0)
        {
            return (false, "Chỉ người phê duyệt (không phải người đề xuất) trả lại được đơn đang chờ duyệt");
        }
        await GhiBuocAsync(phucKhaoId, PhucKhaoBuoc.TraLai, ten, ghiChu);
        await giaoDich.CommitAsync();
        return (true, "Đã trả lại để giám khảo chấm lại");
    }

    public async Task<PhucKhaoCuaToiTrangVM> GetPhucKhaoCuaToiAsync(int sinhVienId)
    {
        var dons = await DonCuaSinhVien(_context.PhucKhaos.Where(p => p.LanThi!.SinhVienDuThi!.SinhVienId == sinhVienId))
            .ToListAsync();
        dons.ForEach(ChuanHoa);

        var moc = DateTime.UtcNow.AddDays(-PhucKhao.SoNgayNhan);
        var conGui = await _context.LanThis
            .Where(l => l.SinhVienDuThi!.SinhVienId == sinhVienId && l.TrangThai != 0 &&
                        l.SinhVienDuThi.LichThi!.TinhTrang == TinhTrangLichThi.CongBo &&
                        l.SinhVienDuThi.LichThi.NgayXacNhanKetQua >= moc &&
                        !_context.PhucKhaos.Any(p => p.LanThiId == l.Id))
            .OrderBy(l => l.SinhVienDuThi!.LichThi!.NgayXacNhanKetQua)
            .Select(l => new LuotChoPhucKhaoVM
            {
                LanThiId = l.Id,
                LichThiId = l.SinhVienDuThi!.LichThiId,
                TenLichThi = l.SinhVienDuThi.LichThi!.TenLichThi,
                LanThu = l.LanThu,
                Diem = l.Diem,
                HanGui = l.SinhVienDuThi.LichThi.NgayXacNhanKetQua!.Value
            })
            .AsNoTracking()
            .ToListAsync();
        conGui.ForEach(l => l.HanGui = Utc(l.HanGui).AddDays(PhucKhao.SoNgayNhan));
        return new PhucKhaoCuaToiTrangVM
        {
            Dons = dons.OrderByDescending(d => d.NgayGui).ToList(),
            ConGuiDuoc = conGui
        };
    }

    // Chỉ chọn những trường sinh viên được xem; phản hồi chỉ được ghi vào PhanHoi khi phê duyệt
    private static IQueryable<PhucKhaoSinhVienVM> DonCuaSinhVien(IQueryable<PhucKhao> q) =>
        q.Select(p => new PhucKhaoSinhVienVM
            {
                LanThiId = p.LanThiId,
                LichThiId = p.LanThi!.SinhVienDuThi!.LichThiId,
                TenLichThi = p.LanThi.SinhVienDuThi.LichThi!.TenLichThi,
                TenMonHoc = p.LanThi.SinhVienDuThi.LichThi.DeThi!.MonHoc.TenMonHoc,
                LanThu = p.LanThi.LanThu,
                LyDo = p.LyDo,
                TrangThai = p.TrangThai,
                NgayGui = p.NgayGui,
                NgayTiepNhan = p.NgayTiepNhan,
                NgayDeXuat = p.NgayDeXuat,
                NgayXuLy = p.NgayXuLy,
                PhanHoi = p.PhanHoi,
                DiemTruoc = p.DiemTruoc,
                DiemSau = p.DiemSau,
                DaCongBo = p.LanThi.SinhVienDuThi.LichThi.NgayXacNhanKetQua != null
            })
            .AsNoTracking();

    // Đặt giờ UTC; kết quả chưa (hoặc không còn) công bố thì không đưa điểm
    private static void ChuanHoa(PhucKhaoSinhVienVM d)
    {
        d.NgayGui = Utc(d.NgayGui);
        d.NgayTiepNhan = Utc(d.NgayTiepNhan);
        d.NgayDeXuat = Utc(d.NgayDeXuat);
        d.NgayXuLy = Utc(d.NgayXuLy);
        if (!d.DaCongBo)
        {
            d.DiemTruoc = d.DiemSau = null;
        }
    }

    private async Task GhiBuocAsync(int phucKhaoId, int buoc, string ten, string? ghiChu)
    {
        _context.PhucKhaoBuocs.Add(new PhucKhaoBuoc
        {
            PhucKhaoId = phucKhaoId,
            Buoc = buoc,
            TenNguoiThucHien = ten,
            GhiChu = ghiChu == null || ghiChu.Length <= KyTuGhiChuToiDa ? ghiChu : ghiChu[..KyTuGhiChuToiDa]
        });
        await _context.SaveChangesAsync();
    }

    private static string? GonGhiChu(string? s)
    {
        s = s?.Trim();
        return string.IsNullOrEmpty(s) ? null : s.Length > KyTuGhiChuToiDa ? s[..KyTuGhiChuToiDa] : s;
    }

    private static List<DeXuatCau> DocDeXuat(string? json) =>
        string.IsNullOrEmpty(json) ? new List<DeXuatCau>() : JsonSerializer.Deserialize<List<DeXuatCau>>(json)!;
}
