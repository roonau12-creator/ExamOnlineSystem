using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Dữ liệu cho người coi thi
public partial class GiamSatService
{
    // Lịch thi còn hiện trong danh sách giám sát trước giờ mở và sau giờ đóng ngần này giờ
    private const int GioQuanTam = 24;
    private const int SoSuKienMoiNhat = 30;

    public async Task<List<LichGiamSatVM>> GetLichGiamSatAsync(HashSet<int>? duocXem)
    {
        var now = DateTime.UtcNow;
        var tu = now.AddHours(-GioQuanTam);
        var den = now.AddHours(GioQuanTam);
        var truyVan = _context.LichThis.Where(l => l.TinhTrang == TinhTrangLichThi.CongBo &&
            ((l.ThoiGianBatDau <= den && l.ThoiGianKetThuc >= tu) ||
             _context.LanThis.Any(x => x.SinhVienDuThi!.LichThiId == l.Id && x.TrangThai == 0)));
        if (duocXem != null)
        {
            var ids = duocXem.ToList();
            truyVan = truyVan.Where(l => ids.Contains(l.Id));
        }

        var ds = await truyVan
            .OrderBy(l => l.ThoiGianBatDau)
            .Select(l => new LichGiamSatVM
            {
                LichThiId = l.Id,
                TenLichThi = l.TenLichThi,
                TenMonHoc = l.DeThi!.MonHoc.TenMonHoc,
                ThoiGianBatDau = l.ThoiGianBatDau,
                ThoiGianKetThuc = l.ThoiGianKetThuc,
                SoThiSinh = _context.SinhVienDuThis.Count(x => x.LichThiId == l.Id),
                SoDangLam = _context.LanThis.Count(x => x.SinhVienDuThi!.LichThiId == l.Id && x.TrangThai == 0),
                SoMatKetNoi = _context.LanThis.Count(x => x.SinhVienDuThi!.LichThiId == l.Id && x.TrangThai == 0 && x.MatKetNoi),
                SoBatThuong = _context.NhatKyThis.Count(x => x.LanThi!.SinhVienDuThi!.LichThiId == l.Id &&
                                                             QuyTacGiamSat.BatThuong.Contains(x.Loai))
            })
            .AsNoTracking()
            .ToListAsync();
        foreach (var l in ds)
        {
            l.ThoiGianBatDau = Utc(l.ThoiGianBatDau);
            l.ThoiGianKetThuc = Utc(l.ThoiGianKetThuc);
        }
        return ds;
    }

    public async Task<TheoDoiThiVM> GetTheoDoiAsync(int lichThiId)
    {
        var lich = await LayThongTinLichAsync(lichThiId);
        if (lich == null)
        {
            return new TheoDoiThiVM();
        }
        var now = DateTime.UtcNow;

        var thiSinhs = await _context.SinhVienDuThis
            .Where(x => x.LichThiId == lichThiId)
            .Select(x => new
            {
                x.Id,
                x.SoBaoDanh,
                x.SinhVien!.MaSinhVien,
                x.SinhVien.HoTen,
                x.SinhVien.ApplicationUserId,
                x.PhongThiId,
                MaPhong = x.PhongThi != null ? x.PhongThi.MaPhong : null,
                x.TrangThai
            })
            .AsNoTracking()
            .ToListAsync();

        var cacLuot = (await _context.LanThis
                .Where(l => l.SinhVienDuThi!.LichThiId == lichThiId)
                .AsNoTracking()
                .ToListAsync())
            .GroupBy(l => l.SinhVienDuThiId)
            // Lượt đang làm nếu có, không thì lượt mới nhất
            .ToDictionary(g => g.Key, g => g.OrderByDescending(l => l.TrangThai == 0).ThenByDescending(l => l.LanThu).First());
        var luotIds = cacLuot.Values.Select(l => l.Id).ToHashSet();

        // Lọc theo lịch thi trong database rồi chọn đúng lượt trong bộ nhớ: không phải gửi hàng trăm tham số
        var soCau = await _context.CauHoiLanThis
            .Where(c => c.LanThi!.SinhVienDuThi!.LichThiId == lichThiId)
            .GroupBy(c => c.LanThiId)
            .Select(g => new { g.Key, So = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.So);
        var daLam = await _context.BaiLams
            .Where(b => b.LanThi!.SinhVienDuThi!.LichThiId == lichThiId &&
                        (b.CauHoiLanThi!.LoaiCauHoi == 2
                            ? b.NoiDungTraLoi != null && b.NoiDungTraLoi != ""
                            : _context.DapAnDaChons.Any(x => x.BaiLamId == b.Id)))
            .GroupBy(b => b.LanThiId)
            .Select(g => new { g.Key, So = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.So);
        var batThuong = await _context.NhatKyThis
            .Where(x => x.LanThi!.SinhVienDuThi!.LichThiId == lichThiId && QuyTacGiamSat.BatThuong.Contains(x.Loai))
            .GroupBy(x => x.LanThiId)
            .Select(g => new { g.Key, So = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.So);
        var anhMoi = await _context.AnhGiamSats
            .Where(a => a.LanThi!.SinhVienDuThi!.LichThiId == lichThiId)
            .GroupBy(a => a.LanThiId)
            .Select(g => new { g.Key, Id = g.Max(a => a.Id) })
            .ToDictionaryAsync(x => x.Key, x => x.Id);
        var dangNhap = await _context.LichSuDangNhaps
            .Where(d => _context.SinhVienDuThis.Any(x => x.LichThiId == lichThiId &&
                                                          x.SinhVien!.ApplicationUserId == d.ApplicationUserId))
            .GroupBy(d => d.ApplicationUserId)
            .Select(g => new { g.Key, Luc = g.Max(d => d.ThoiGian) })
            .ToDictionaryAsync(x => x.Key, x => x.Luc);

        var vm = new TheoDoiThiVM();
        foreach (var ts in thiSinhs.OrderBy(x => x.SoBaoDanh ?? int.MaxValue).ThenBy(x => x.MaSinhVien))
        {
            var luot = cacLuot.GetValueOrDefault(ts.Id);
            var (trangThai, conLai) = TrangThaiCua(luot, ts.TrangThai, lich.Value.ThoiLuong, lich.Value.DongLuc, now);
            var dong = new ThiSinhTheoDoiVM
            {
                SinhVienDuThiId = ts.Id,
                SoBaoDanh = ts.SoBaoDanh,
                MaSinhVien = ts.MaSinhVien,
                HoTen = ts.HoTen,
                PhongThiId = ts.PhongThiId,
                MaPhong = ts.MaPhong,
                TrangThai = trangThai,
                ConLaiGiay = conLai,
                DangNhapLuc = dangNhap.TryGetValue(ts.ApplicationUserId, out var luc) ? Utc(luc) : null
            };
            if (luot != null)
            {
                dong.LanThiId = luot.Id;
                dong.LanThu = luot.LanThu;
                dong.SoCau = soCau.GetValueOrDefault(luot.Id);
                dong.SoDaLam = daLam.GetValueOrDefault(luot.Id);
                dong.PhutBuThem = luot.PhutBuThem;
                dong.SoRoiTab = luot.SoLanRoiTab;
                dong.SoBatThuong = batThuong.GetValueOrDefault(luot.Id);
                dong.LyDoDinhChi = luot.LyDoDinhChi;
                dong.BatDau = Utc(luot.ThoiGianBatDau);
                dong.NopBai = luot.ThoiGianNopBai.HasValue ? Utc(luot.ThoiGianNopBai.Value) : null;
                dong.TinHieuCachGiay = luot.LanCuoiTinHieu.HasValue
                    ? Math.Max(0, (int)(now - Utc(luot.LanCuoiTinHieu.Value)).TotalSeconds)
                    : null;
                dong.Ip = luot.IpGanNhat;
                dong.TrinhDuyet = luot.TrinhDuyet;
                dong.Camera = luot.TrangThaiCamera;
                dong.AnhId = anhMoi.TryGetValue(luot.Id, out var anhId) ? anhId : null;
                dong.PhutDaKhoa = PhutDaKhoa(luot, now);
            }
            vm.ThiSinhs.Add(dong);
        }

        var suKiens = await _context.NhatKyThis
            .Where(x => x.LanThi!.SinhVienDuThi!.LichThiId == lichThiId &&
                        (QuyTacGiamSat.BatThuong.Contains(x.Loai) || x.Loai == LoaiNhatKy.DinhChi))
            .OrderByDescending(x => x.Id)
            // Người coi thi chỉ thao tác được một phòng vẫn cần đủ sự kiện của phòng mình nên lấy rộng rồi mới lọc
            .Take(SoSuKienMoiNhat * 10)
            .Select(x => new
            {
                x.Id,
                x.ThoiGian,
                x.Loai,
                x.MoTa,
                x.LanThi!.SinhVienDuThiId,
                x.LanThi.SinhVienDuThi!.PhongThiId,
                x.LanThi.SinhVienDuThi.SinhVien!.MaSinhVien,
                x.LanThi.SinhVienDuThi.SinhVien.HoTen
            })
            .AsNoTracking()
            .ToListAsync();
        vm.SuKiens = suKiens.Select(x => new SuKienTheoDoiVM
        {
            Id = x.Id,
            SinhVienDuThiId = x.SinhVienDuThiId,
            PhongThiId = x.PhongThiId,
            MaSinhVien = x.MaSinhVien,
            HoTen = x.HoTen,
            ThoiGian = Utc(x.ThoiGian),
            Loai = QuyTacGiamSat.TenLoai(x.Loai),
            MoTa = x.MoTa
        }).ToList();
        return vm;
    }

    public async Task<ThiSinhGiamSatVM?> GetThiSinhAsync(int sinhVienDuThiId, int? lanThiId)
    {
        var vm = await _context.SinhVienDuThis
            .Where(x => x.Id == sinhVienDuThiId)
            .Select(x => new ThiSinhGiamSatVM
            {
                SinhVienDuThiId = x.Id,
                LichThiId = x.LichThiId,
                TenLichThi = x.LichThi!.TenLichThi,
                DaXacNhanKetQua = x.LichThi.NgayXacNhanKetQua != null,
                CoCamera = x.LichThi.GiamSatWebcam,
                MaSinhVien = x.SinhVien!.MaSinhVien,
                HoTen = x.SinhVien.HoTen,
                SoBaoDanh = x.SoBaoDanh,
                PhongThiId = x.PhongThiId,
                MaPhong = x.PhongThi != null ? x.PhongThi.MaPhong : null
            })
            .AsNoTracking()
            .FirstOrDefaultAsync();
        if (vm == null)
        {
            return null;
        }

        var userId = await _context.SinhVienDuThis.Where(x => x.Id == sinhVienDuThiId)
            .Select(x => x.SinhVien!.ApplicationUserId)
            .FirstAsync();
        vm.DangNhaps = await _context.LichSuDangNhaps
            .Where(d => d.ApplicationUserId == userId)
            .OrderByDescending(d => d.ThoiGian)
            .Take(20)
            .AsNoTracking()
            .ToListAsync();

        vm.CacLuot = await _context.LanThis
            .Where(l => l.SinhVienDuThiId == sinhVienDuThiId)
            .OrderBy(l => l.LanThu)
            .AsNoTracking()
            .ToListAsync();
        vm.Luot = vm.CacLuot.FirstOrDefault(l => l.Id == lanThiId)
                  ?? vm.CacLuot.OrderByDescending(l => l.TrangThai == 0).ThenByDescending(l => l.LanThu).FirstOrDefault();
        if (vm.Luot == null)
        {
            return vm;
        }

        var luot = vm.Luot;
        var lich = (await LayThongTinLichAsync(vm.LichThiId))!.Value;
        var now = DateTime.UtcNow;
        (vm.TrangThai, vm.ConLaiGiay) = TrangThaiCua(luot, 0, lich.ThoiLuong, lich.DongLuc, now);
        vm.SoCau = await _context.CauHoiLanThis.CountAsync(c => c.LanThiId == luot.Id);
        vm.SoDaLam = await _context.BaiLams.CountAsync(b => b.LanThiId == luot.Id &&
            (b.CauHoiLanThi!.LoaiCauHoi == 2
                ? b.NoiDungTraLoi != null && b.NoiDungTraLoi != ""
                : _context.DapAnDaChons.Any(x => x.BaiLamId == b.Id)));
        vm.PhutDaKhoa = PhutDaKhoa(luot, now);
        vm.ChoThiTiepDuoc = luot.TrangThai == QuyTacLuotThi.LanThiBiDinhChi && !vm.DaXacNhanKetQua &&
                            vm.CacLuot.All(l => l.LanThu <= luot.LanThu);
        vm.NhatKy = await _context.NhatKyThis
            .Where(x => x.LanThiId == luot.Id)
            .OrderByDescending(x => x.ThoiGian).ThenByDescending(x => x.Id)
            .AsNoTracking()
            .ToListAsync();
        vm.Anhs = await _context.AnhGiamSats
            .Where(a => a.LanThiId == luot.Id)
            .OrderByDescending(a => a.Id)
            .AsNoTracking()
            .ToListAsync();
        return vm;
    }

    public async Task<(bool LaGiamThi, int? PhongThiId)> GetPhanCongAsync(int lichThiId, string userId)
    {
        var x = await _context.GiamThiLichThis
            .Where(g => g.LichThiId == lichThiId && g.ApplicationUserId == userId)
            .Select(g => new { g.PhongThiId })
            .FirstOrDefaultAsync();
        return x == null ? (false, null) : (true, x.PhongThiId);
    }

    public async Task<(int LichThiId, int SinhVienDuThiId, int? PhongThiId)?> GetViTriAsync(int lanThiId)
    {
        var x = await _context.LanThis
            .Where(l => l.Id == lanThiId)
            .Select(l => new { l.SinhVienDuThi!.LichThiId, l.SinhVienDuThiId, l.SinhVienDuThi.PhongThiId })
            .FirstOrDefaultAsync();
        return x == null ? null : (x.LichThiId, x.SinhVienDuThiId, x.PhongThiId);
    }

    public async Task<(int LanThiId, string TenFile)?> GetAnhAsync(int anhId)
    {
        var x = await _context.AnhGiamSats
            .Where(a => a.Id == anhId)
            .Select(a => new { a.LanThiId, a.TenFile })
            .FirstOrDefaultAsync();
        return x == null ? null : (x.LanThiId, x.TenFile);
    }

    public async Task<List<(int LanThiId, string TenFile)>> XoaAnhAsync(int lichThiId)
    {
        var ds = await _context.AnhGiamSats
            .Where(a => a.LanThi!.SinhVienDuThi!.LichThiId == lichThiId)
            .ToListAsync();
        _context.AnhGiamSats.RemoveRange(ds);
        await _context.SaveChangesAsync();
        return ds.Select(a => (a.LanThiId, a.TenFile)).ToList();
    }

    private async Task<(int ThoiLuong, DateTime DongLuc)?> LayThongTinLichAsync(int lichThiId)
    {
        var x = await _context.LichThis
            .Where(l => l.Id == lichThiId)
            .Select(l => new { ThoiLuong = l.ThoiLuongRieng ?? l.DeThi!.ThoiLuong, l.ThoiGianKetThuc })
            .FirstOrDefaultAsync();
        return x == null ? null : (x.ThoiLuong, x.ThoiGianKetThuc);
    }

    private static (string TrangThai, int? ConLaiGiay) TrangThaiCua(LanThi? luot, int trangThaiDuThi, int thoiLuong,
        DateTime dongLuc, DateTime now)
    {
        if (luot == null)
        {
            return (trangThaiDuThi == 2 ? MaTrangThaiThi.DaNop : MaTrangThaiThi.ChuaVao, null);
        }
        if (luot.TrangThai != 0)
        {
            return (luot.TrangThai == QuyTacLuotThi.LanThiBiDinhChi ? MaTrangThaiThi.DinhChi
                : luot.TrangThai == 2 ? MaTrangThaiThi.HetGio : MaTrangThaiThi.DaNop, null);
        }
        var conLai = (int)Math.Floor((QuyTacLuotThi.HanNop(luot.ThoiGianBatDau, thoiLuong, dongLuc, luot.PhutBuThem) - now).TotalSeconds);
        if (conLai <= 0)
        {
            return (MaTrangThaiThi.HetGio, 0); // tác vụ nền sẽ đóng bài trong ít giây
        }
        var cuoi = Utc(luot.LanCuoiTinHieu ?? luot.ThoiGianBatDau);
        var matKetNoi = luot.MatKetNoi || (now - cuoi).TotalSeconds > QuyTacGiamSat.MatKetNoiSauGiay;
        return (matKetNoi ? MaTrangThaiThi.MatKetNoi : MaTrangThaiThi.DangLam, conLai);
    }

    // Số phút bài bị đình chỉ đã bị khóa: gợi ý số phút bù khi cho thi tiếp
    private static int PhutDaKhoa(LanThi luot, DateTime now) =>
        luot.TrangThai == QuyTacLuotThi.LanThiBiDinhChi && luot.ThoiGianNopBai is { } khoaLuc
            ? Math.Clamp((int)Math.Ceiling((now - Utc(khoaLuc)).TotalMinutes), 0, QuyTacGiamSat.PhutMoiLanToiDa)
            : 0;

    private static DateTime Utc(DateTime t) => DateTime.SpecifyKind(t, DateTimeKind.Utc);
}
