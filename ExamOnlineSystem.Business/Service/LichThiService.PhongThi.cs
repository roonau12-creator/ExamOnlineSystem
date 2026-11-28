using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Phòng thi, số báo danh, thêm / bớt thí sinh, kiểm tra trùng và đổi tình trạng lịch thi
public partial class LichThiService
{
    public async Task<List<XungDotVM>> GetXungDotAsync(int? lichThiId, IEnumerable<int> lopIds,
        IEnumerable<int> phongIds, DateTime batDau, DateTime ketThuc)
    {
        var lop = lopIds.Distinct().ToList();
        var phong = phongIds.Distinct().ToList();
        var lichKhac = LichTrungKhung(lichThiId, batDau, ketThuc);
        var ds = new List<XungDotVM>();

        var phongTrung = await (from p in _context.PhongLichThis
                join l in lichKhac on p.LichThiId equals l.Id
                where phong.Contains(p.PhongThiId)
                orderby p.PhongThi!.MaPhong
                select new { p.PhongThi!.MaPhong, l.TenLichThi, l.ThoiGianBatDau, l.ThoiGianKetThuc })
            .ToListAsync();
        ds.AddRange(phongTrung.Select(x => new XungDotVM(true,
            $"Phòng {x.MaPhong} đã dùng cho lịch thi \"{x.TenLichThi}\" ({KhungGio(x.ThoiGianBatDau, x.ThoiGianKetThuc)})")));

        if (lichThiId == null)
        {
            ds.AddRange(await TrungThiSinhThemRiengAsync(lichKhac, lop, new List<int>(), new List<int>()));
            return ds;
        }

        var giamThi = await _context.GiamThiLichThis
            .Where(x => x.LichThiId == lichThiId)
            .Select(x => x.ApplicationUserId)
            .ToListAsync();
        ds.AddRange((await TrungGiamThiAsync(lichKhac, giamThi)).Select(m => new XungDotVM(false, m)));

        var themRieng = await _context.SinhVienDuThis
            .Where(x => x.LichThiId == lichThiId && x.ThemThuCong)
            .Select(x => x.SinhVienId)
            .ToListAsync();
        var biLoai = await _context.SinhVienBiLoais
            .Where(x => x.LichThiId == lichThiId)
            .Select(x => x.SinhVienId)
            .ToListAsync();
        ds.AddRange(await TrungThiSinhThemRiengAsync(lichKhac, lop, themRieng, biLoai));
        return ds;
    }

    // Lịch khác (chưa hủy) có khung giờ giao với [batDau, ketThuc]
    private IQueryable<LichThi> LichTrungKhung(int? boQuaId, DateTime batDau, DateTime ketThuc) =>
        _context.LichThis.Where(l => l.Id != boQuaId && l.TinhTrang != TinhTrangLichThi.DaHuy &&
                                     l.ThoiGianBatDau < ketThuc && batDau < l.ThoiGianKetThuc);

    private async Task<List<string>> TrungGiamThiAsync(IQueryable<LichThi> lichKhac, List<string> userIds)
    {
        var ds = await (from g in _context.GiamThiLichThis
                join l in lichKhac on g.LichThiId equals l.Id
                where userIds.Contains(g.ApplicationUserId)
                select new { g.ApplicationUser!.HoTen, l.TenLichThi, l.ThoiGianBatDau, l.ThoiGianKetThuc })
            .ToListAsync();
        return ds.Select(x =>
            $"Giám thị {x.HoTen} đã được phân công lịch thi \"{x.TenLichThi}\" ({KhungGio(x.ThoiGianBatDau, x.ThoiGianKetThuc)})")
            .ToList();
    }

    // Trùng giờ ở mức từng sinh viên mà kiểm tra theo lớp không thấy: người được thêm riêng ở lịch này hoặc lịch kia
    private async Task<IEnumerable<XungDotVM>> TrungThiSinhThemRiengAsync(IQueryable<LichThi> lichKhac,
        List<int> lopIds, List<int> themRiengCuaLich, List<int> biLoai)
    {
        var ds = await (from x in _context.SinhVienDuThis
                join l in lichKhac on x.LichThiId equals l.Id
                where themRiengCuaLich.Contains(x.SinhVienId) ||
                      (x.ThemThuCong && lopIds.Contains(x.SinhVien!.LopId) && !biLoai.Contains(x.SinhVienId))
                orderby x.SinhVien!.MaSinhVien
                select new { x.SinhVien!.MaSinhVien, x.SinhVien.HoTen, l.TenLichThi, l.ThoiGianBatDau, l.ThoiGianKetThuc })
            .Take(20)
            .ToListAsync();
        return ds.Select(x => new XungDotVM(false,
            $"Thí sinh {x.MaSinhVien} – {x.HoTen} bị trùng giờ với lịch thi \"{x.TenLichThi}\" " +
            $"({KhungGio(x.ThoiGianBatDau, x.ThoiGianKetThuc)})"));
    }

    private static string KhungGio(DateTime batDau, DateTime ketThuc)
    {
        var bd = DateTime.SpecifyKind(batDau, DateTimeKind.Utc).ToLocalTime();
        var kt = DateTime.SpecifyKind(ketThuc, DateTimeKind.Utc).ToLocalTime();
        return $"{bd:dd/MM/yyyy HH:mm} – {kt:HH:mm}";
    }

    public async Task<int> DemThiSinhAsync(int? lichThiId, IEnumerable<int> lopIds)
    {
        var lop = lopIds.Distinct().ToList();
        var theoLop = await _context.SinhViens.CountAsync(s => lop.Contains(s.LopId) &&
            !_context.SinhVienBiLoais.Any(b => b.LichThiId == lichThiId && b.SinhVienId == s.Id));
        var themRieng = lichThiId == null
            ? 0
            : await _context.SinhVienDuThis.CountAsync(x =>
                x.LichThiId == lichThiId && x.ThemThuCong && !lop.Contains(x.SinhVien!.LopId));
        return theoLop + themRieng;
    }

    public async Task<bool> DaCoNguoiThiAsync(int lichThiId) =>
        await _context.SinhVienDuThis.AnyAsync(x => x.LichThiId == lichThiId && x.TrangThai != 0) ||
        await _context.LanThis.AnyAsync(l => l.SinhVienDuThi!.LichThiId == lichThiId);

    // Đánh lại số báo danh theo lớp, mã sinh viên rồi xếp lần lượt vào các phòng (thứ tự mã phòng).
    // chiaDeu: số người các phòng gần bằng nhau; ngược lại xếp đầy từng phòng. Người vượt sức chứa chưa có phòng
    public async Task<(int SoThiSinh, int ChuaCoPhong)> ChiaPhongAsync(int lichThiId, bool chiaDeu)
    {
        await DongBoThiSinhAsync(lichThiId);
        var thiSinh = await _context.SinhVienDuThis
            .Where(x => x.LichThiId == lichThiId)
            .OrderBy(x => x.SinhVien!.Lop!.MaLop)
            .ThenBy(x => x.SinhVien!.MaSinhVien)
            .ToListAsync();
        var phong = await PhongCuaLichAsync(lichThiId);

        var soCho = new int[phong.Count];
        if (chiaDeu)
        {
            // Phát từng chỗ cho phòng đang ít người nhất mà còn trống
            for (var i = 0; i < thiSinh.Count; i++)
            {
                var ung = Enumerable.Range(0, phong.Count).Where(p => soCho[p] < phong[p].SucChua).ToList();
                if (ung.Count == 0)
                {
                    break;
                }
                soCho[ung.MinBy(p => soCho[p])]++;
            }
        }
        else
        {
            var conLai = thiSinh.Count;
            for (var p = 0; p < phong.Count; p++)
            {
                soCho[p] = Math.Min(conLai, phong[p].SucChua);
                conLai -= soCho[p];
            }
        }

        var viTri = 0;
        for (var p = 0; p < phong.Count; p++)
        {
            for (var k = 0; k < soCho[p]; k++)
            {
                thiSinh[viTri++].PhongThiId = phong[p].Id;
            }
        }
        for (var i = 0; i < thiSinh.Count; i++)
        {
            thiSinh[i].SoBaoDanh = i + 1;
            if (i >= viTri)
            {
                thiSinh[i].PhongThiId = null;
            }
        }
        await _context.SaveChangesAsync();
        return (thiSinh.Count, phong.Count == 0 ? 0 : thiSinh.Count - viTri);
    }

    public async Task<List<PhongThi>> PhongCuaLichAsync(int lichThiId) =>
        await _context.PhongLichThis
            .Where(x => x.LichThiId == lichThiId)
            .OrderBy(x => x.PhongThi!.MaPhong)
            .Select(x => x.PhongThi!)
            .AsNoTracking()
            .ToListAsync();

    // Người vào danh sách sau khi đã chia phòng: lấy số báo danh kế tiếp và phòng đầu tiên còn chỗ
    private async Task XepChoNguoiMoiAsync(SinhVienDuThi moi)
    {
        var soLonNhat = await _context.SinhVienDuThis
            .Where(x => x.LichThiId == moi.LichThiId)
            .MaxAsync(x => x.SoBaoDanh);
        if (soLonNhat == null)
        {
            return;
        }
        moi.SoBaoDanh = soLonNhat + 1;
        var daXep = await _context.SinhVienDuThis
            .Where(x => x.LichThiId == moi.LichThiId && x.PhongThiId != null)
            .GroupBy(x => x.PhongThiId!.Value)
            .Select(g => new { g.Key, SoNguoi = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.SoNguoi);
        moi.PhongThiId = (await PhongCuaLichAsync(moi.LichThiId))
            .FirstOrDefault(p => daXep.GetValueOrDefault(p.Id) < p.SucChua)?.Id;
    }

    public async Task<(bool Success, string Message)> ThemThiSinhAsync(int lichThiId, string maSinhVien)
    {
        var ma = maSinhVien.Trim();
        var sv = await _context.SinhViens.AsNoTracking().FirstOrDefaultAsync(s => s.MaSinhVien == ma);
        if (sv == null)
        {
            return (false, $"Không tìm thấy sinh viên có mã \"{ma}\"");
        }
        if (await _context.SinhVienDuThis.AnyAsync(x => x.LichThiId == lichThiId && x.SinhVienId == sv.Id))
        {
            return (false, $"{sv.MaSinhVien} – {sv.HoTen} đã có trong danh sách dự thi");
        }

        var lich = await _context.LichThis.AsNoTracking().FirstAsync(l => l.Id == lichThiId);
        var trung = await (from x in _context.SinhVienDuThis
                join l in LichTrungKhung(lichThiId, lich.ThoiGianBatDau, lich.ThoiGianKetThuc) on x.LichThiId equals l.Id
                where x.SinhVienId == sv.Id
                select l.TenLichThi)
            .FirstOrDefaultAsync();
        if (trung != null)
        {
            return (false, $"{sv.MaSinhVien} – {sv.HoTen} bị trùng giờ với lịch thi \"{trung}\"");
        }

        var theoLop = await _context.LichThiLops.AnyAsync(x => x.LichThiId == lichThiId && x.LopId == sv.LopId);
        var moi = new SinhVienDuThi { LichThiId = lichThiId, SinhVienId = sv.Id, ThemThuCong = !theoLop };
        await XepChoNguoiMoiAsync(moi);
        _context.SinhVienDuThis.Add(moi);
        _context.SinhVienBiLoais.RemoveRange(
            _context.SinhVienBiLoais.Where(x => x.LichThiId == lichThiId && x.SinhVienId == sv.Id));
        await _context.SaveChangesAsync();
        return (true, $"Đã thêm {sv.MaSinhVien} – {sv.HoTen} vào danh sách dự thi");
    }

    public async Task<(bool Success, string Message)> BoThiSinhAsync(int lichThiId, int duThiId, string? lyDo)
    {
        var duThi = await _context.SinhVienDuThis
            .Include(x => x.SinhVien)
            .FirstOrDefaultAsync(x => x.Id == duThiId && x.LichThiId == lichThiId);
        if (duThi?.SinhVien == null)
        {
            return (false, "Thí sinh không có trong danh sách của lịch thi này");
        }
        var sv = duThi.SinhVien;
        if (duThi.TrangThai != 0 || await _context.LanThis.AnyAsync(l => l.SinhVienDuThiId == duThiId))
        {
            return (false, $"{sv.MaSinhVien} – {sv.HoTen} đã vào thi nên không bỏ được");
        }

        // Người thuộc lớp tham gia phải ghi lại là bị loại, nếu không lần đồng bộ sau sẽ thêm lại
        if (await _context.LichThiLops.AnyAsync(x => x.LichThiId == lichThiId && x.LopId == sv.LopId))
        {
            if (string.IsNullOrWhiteSpace(lyDo))
            {
                return (false, "Vui lòng nhập lý do loại thí sinh");
            }
            _context.SinhVienBiLoais.Add(new SinhVienBiLoai
            {
                LichThiId = lichThiId,
                SinhVienId = sv.Id,
                LyDo = lyDo.Trim().Length > 500 ? lyDo.Trim()[..500] : lyDo.Trim()
            });
        }
        _context.SinhVienDuThis.Remove(duThi);
        await _context.SaveChangesAsync();
        return (true, $"Đã bỏ {sv.MaSinhVien} – {sv.HoTen} khỏi danh sách dự thi");
    }

    public async Task<List<SinhVienBiLoai>> GetBiLoaiAsync(int lichThiId) =>
        await _context.SinhVienBiLoais
            .Include(x => x.SinhVien)!.ThenInclude(s => s!.Lop)
            .Where(x => x.LichThiId == lichThiId)
            .OrderBy(x => x.SinhVien!.MaSinhVien)
            .AsNoTracking()
            .ToListAsync();

    public async Task DoiTinhTrangAsync(int lichThiId, int tinhTrang, string? lyDoHuy)
    {
        var lt = await _context.LichThis.FindAsync(lichThiId)
                 ?? throw new KeyNotFoundException("Không tìm thấy lịch thi");
        lt.TinhTrang = tinhTrang;
        lt.LyDoHuy = tinhTrang == TinhTrangLichThi.DaHuy ? lyDoHuy : null;
        await _context.SaveChangesAsync();
    }
}
