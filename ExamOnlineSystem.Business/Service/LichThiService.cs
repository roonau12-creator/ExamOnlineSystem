using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

public partial class LichThiService : ILichThiService
{
    private readonly ApplicationDbContext _context;

    public LichThiService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<LichThiListItemVM>> GetAllLichThiAsync()
    {
        var ds = await _context.LichThis
            .OrderBy(l => l.ThoiGianBatDau)
            .Select(l => new LichThiListItemVM
            {
                Id = l.Id,
                TenLichThi = l.TenLichThi,
                DeThiId = l.DeThiId,
                KyThiId = l.KyThiId,
                MaDeThi = l.DeThi!.MaDeThi,
                TenDeThi = l.DeThi!.TenDeThi,
                TenMonHoc = l.DeThi!.MonHoc.TenMonHoc,
                ThoiLuong = l.ThoiLuongRieng ?? l.DeThi!.ThoiLuong,
                ThoiGianBatDau = l.ThoiGianBatDau,
                ThoiGianKetThuc = l.ThoiGianKetThuc,
                GiaoVienId = l.GiaoVienId,
                TenGiaoVien = l.GiaoVien!.HoTen,
                GhiChu = l.GhiChu,
                Lops = l.LichThiLops.OrderBy(x => x.Lop!.TenLop).Select(x => x.Lop!.TenLop).ToList(),
                TinhTrang = l.TinhTrang,
                Phongs = l.PhongLichThis.OrderBy(x => x.PhongThi!.MaPhong).Select(x => x.PhongThi!.MaPhong).ToList(),
                // Danh sách dự thi, cộng người mới vào lớp mà chưa được đồng bộ
                SoSinhVien = _context.SinhVienDuThis.Count(x => x.LichThiId == l.Id) +
                             _context.SinhViens.Count(s => l.LichThiLops.Any(x => x.LopId == s.LopId) &&
                                 !_context.SinhVienDuThis.Any(x => x.LichThiId == l.Id && x.SinhVienId == s.Id) &&
                                 !_context.SinhVienBiLoais.Any(x => x.LichThiId == l.Id && x.SinhVienId == s.Id))
            })
            .AsNoTracking()
            .ToListAsync();

        // Giờ trong DB là UTC; đảm bảo Kind=Utc trước khi đổi giờ hiển thị
        foreach (var l in ds)
        {
            l.ThoiGianBatDau = DateTime.SpecifyKind(l.ThoiGianBatDau, DateTimeKind.Utc);
            l.ThoiGianKetThuc = DateTime.SpecifyKind(l.ThoiGianKetThuc, DateTimeKind.Utc);
        }
        return ds;
    }

    public async Task<int> CountLichThiTheoDeAsync(int deThiId)
    {
        return await _context.LichThis.CountAsync(l => l.DeThiId == deThiId);
    }

    public async Task<List<LopChonVM>> GetLopChoLichThiAsync()
    {
        return await _context.Lops
            .OrderBy(l => l.Khoa!.SoThuTu).ThenBy(l => l.TenLop)
            .Select(l => new LopChonVM
            {
                Id = l.Id,
                MaLop = l.MaLop,
                TenLop = l.TenLop,
                TenKhoa = l.Khoa!.TenKhoa,
                SoSinhVien = _context.SinhViens.Count(s => s.LopId == l.Id)
            })
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<List<TrungLichVM>> GetLichTrungGioAsync(IEnumerable<int> lopIds, DateTime batDau, DateTime ketThuc, int? boQuaId = null)
    {
        var ids = lopIds.Distinct().ToList();
        // Hai khung giờ giao nhau khi: bắt đầu A < kết thúc B và bắt đầu B < kết thúc A
        var ds = await _context.LichThiLops
            .Where(x => ids.Contains(x.LopId) && x.LichThiId != boQuaId &&
                        x.LichThi!.TinhTrang != TinhTrangLichThi.DaHuy &&
                        x.LichThi!.ThoiGianBatDau < ketThuc && batDau < x.LichThi.ThoiGianKetThuc)
            .OrderBy(x => x.LichThi!.ThoiGianBatDau)
            .Select(x => new TrungLichVM
            {
                TenLop = x.Lop!.TenLop,
                TenLichThi = x.LichThi!.TenLichThi,
                ThoiGianBatDau = x.LichThi.ThoiGianBatDau,
                ThoiGianKetThuc = x.LichThi.ThoiGianKetThuc
            })
            .AsNoTracking()
            .ToListAsync();
        foreach (var t in ds)
        {
            t.ThoiGianBatDau = DateTime.SpecifyKind(t.ThoiGianBatDau, DateTimeKind.Utc);
            t.ThoiGianKetThuc = DateTime.SpecifyKind(t.ThoiGianKetThuc, DateTimeKind.Utc);
        }
        return ds;
    }

    public async Task<LichThi?> GetLichThiByIdAsync(int id)
    {
        var lt = await _context.LichThis
            .Include(l => l.LichThiLops)
            .Include(l => l.PhongLichThis)
            .Include(l => l.CaThi)
            .Include(l => l.DeThi)
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == id);
        if (lt != null)
        {
            lt.ThoiGianBatDau = DateTime.SpecifyKind(lt.ThoiGianBatDau, DateTimeKind.Utc);
            lt.ThoiGianKetThuc = DateTime.SpecifyKind(lt.ThoiGianKetThuc, DateTimeKind.Utc);
        }
        return lt;
    }

    public async Task UpdateLichThiAsync(LichThi lichThi, IEnumerable<int> lopIds, IEnumerable<int> phongIds)
    {
        var entity = await _context.LichThis
                         .Include(l => l.LichThiLops)
                         .Include(l => l.PhongLichThis)
                         .FirstOrDefaultAsync(l => l.Id == lichThi.Id)
                     ?? throw new KeyNotFoundException("Không tìm thấy lịch thi");
        entity.TenLichThi = lichThi.TenLichThi;
        entity.DeThiId = lichThi.DeThiId;
        entity.ThoiGianBatDau = lichThi.ThoiGianBatDau;
        entity.ThoiGianKetThuc = lichThi.ThoiGianKetThuc;
        entity.CaThiId = lichThi.CaThiId;
        entity.GhiChu = lichThi.GhiChu;
        entity.ChepCauHinhTu(lichThi);

        // Đồng bộ lớp: giữ lớp còn chọn, thêm lớp mới, bỏ lớp không còn chọn
        var moi = lopIds.Distinct().ToHashSet();
        var doiLop = !moi.SetEquals(entity.LichThiLops.Select(x => x.LopId));
        _context.LichThiLops.RemoveRange(entity.LichThiLops.Where(x => !moi.Contains(x.LopId)).ToList());
        foreach (var lopId in moi.Where(id => entity.LichThiLops.All(x => x.LopId != id)))
        {
            entity.LichThiLops.Add(new LichThiLop { LopId = lopId });
        }

        // Đồng bộ phòng; phòng bị bỏ thì thí sinh và giám thị đang gắn với phòng đó thành chưa có phòng
        var phong = phongIds.Distinct().ToHashSet();
        var phongBo = entity.PhongLichThis.Where(x => !phong.Contains(x.PhongThiId)).ToList();
        var doiPhong = phongBo.Count > 0 || phong.Any(id => entity.PhongLichThis.All(x => x.PhongThiId != id));
        _context.PhongLichThis.RemoveRange(phongBo);
        foreach (var phongId in phong.Where(id => entity.PhongLichThis.All(x => x.PhongThiId != id)))
        {
            entity.PhongLichThis.Add(new PhongLichThi { PhongThiId = phongId });
        }
        var idPhongBo = phongBo.Select(x => x.PhongThiId).ToList();
        if (idPhongBo.Count > 0)
        {
            foreach (var g in await _context.GiamThiLichThis
                         .Where(x => x.LichThiId == entity.Id && x.PhongThiId != null && idPhongBo.Contains(x.PhongThiId.Value))
                         .ToListAsync())
            {
                g.PhongThiId = null;
            }
        }

        // Đồng bộ SinhVienDuThi theo danh sách lớp mới. Người thêm riêng được giữ lại; người đã vào thi cũng vậy
        var svHienCo = await _context.SinhVienDuThis
            .Include(x => x.SinhVien)
            .Where(x => x.LichThiId == entity.Id)
            .ToListAsync();
        foreach (var x in svHienCo)
        {
            if (x.PhongThiId != null && idPhongBo.Contains(x.PhongThiId.Value))
            {
                x.PhongThiId = null;
            }
            if (x.SinhVien != null && moi.Contains(x.SinhVien.LopId))
            {
                x.ThemThuCong = false; // lớp của họ đã được chọn
            }
        }
        _context.SinhVienDuThis.RemoveRange(svHienCo.Where(x =>
            x.TrangThai == 0 && !x.ThemThuCong && (x.SinhVien == null || !moi.Contains(x.SinhVien.LopId))));
        // Lớp bị bỏ thì danh sách loại của lớp đó không còn ý nghĩa
        _context.SinhVienBiLoais.RemoveRange(await _context.SinhVienBiLoais
            .Where(x => x.LichThiId == entity.Id && !moi.Contains(x.SinhVien!.LopId))
            .ToListAsync());

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.SaveChangesAsync();
        await DongBoThiSinhAsync(entity.Id);
        // Đổi lớp hoặc phòng khi chưa ai vào thi: chia lại phòng và số báo danh
        if ((doiLop || doiPhong) && !await DaCoNguoiThiAsync(entity.Id))
        {
            await ChiaPhongAsync(entity.Id, chiaDeu: false);
        }
        await transaction.CommitAsync();
    }

    public async Task<LichThi> CreateLichThiAsync(LichThi lichThi, IEnumerable<int> lopIds, IEnumerable<int> phongIds)
    {
        foreach (var lopId in lopIds.Distinct())
        {
            lichThi.LichThiLops.Add(new LichThiLop { LopId = lopId });
        }
        foreach (var phongId in phongIds.Distinct())
        {
            lichThi.PhongLichThis.Add(new PhongLichThi { PhongThiId = phongId });
        }
        _context.LichThis.Add(lichThi);

        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.SaveChangesAsync();
        await ChiaPhongAsync(lichThi.Id, chiaDeu: false); // thêm thí sinh, đánh số báo danh, xếp phòng
        await transaction.CommitAsync();
        return lichThi;
    }

    // Thêm sinh viên của các lớp tham gia còn thiếu trong danh sách dự thi, trừ người đã bị loại
    private async Task DongBoThiSinhAsync(int lichThiId)
    {
        var thieuIds = await _context.SinhViens
            .Where(s => _context.LichThiLops.Any(x => x.LichThiId == lichThiId && x.LopId == s.LopId) &&
                        !_context.SinhVienDuThis.Any(x => x.LichThiId == lichThiId && x.SinhVienId == s.Id) &&
                        !_context.SinhVienBiLoais.Any(x => x.LichThiId == lichThiId && x.SinhVienId == s.Id))
            .Select(s => s.Id)
            .ToListAsync();
        if (thieuIds.Count > 0)
        {
            _context.SinhVienDuThis.AddRange(thieuIds.Select(id =>
                new SinhVienDuThi { LichThiId = lichThiId, SinhVienId = id, TrangThai = 0 }));
            await _context.SaveChangesAsync();
        }
    }

    public async Task<List<SinhVienDuThi>> GetSinhVienDuThiByLichThiAsync(int lichThiId)
    {
        // Đảm bảo đồng bộ sinh viên còn thiếu (cho lịch thi tạo trước khi có bảng SinhVienDuThis hoặc sinh viên mới vào lớp)
        await DongBoThiSinhAsync(lichThiId);

        var ds = await _context.SinhVienDuThis
            .Include(x => x.SinhVien)!.ThenInclude(s => s!.Lop)
            .Include(x => x.PhongThi)
            .Where(x => x.LichThiId == lichThiId)
            .OrderBy(x => x.SinhVien!.Lop!.MaLop)
            .ThenBy(x => x.SinhVien!.MaSinhVien)
            .AsNoTracking()
            .ToListAsync();

        foreach (var item in ds)
        {
            if (item.ThoiGianBatDau.HasValue)
                item.ThoiGianBatDau = DateTime.SpecifyKind(item.ThoiGianBatDau.Value, DateTimeKind.Utc);
            if (item.ThoiGianNopBai.HasValue)
                item.ThoiGianNopBai = DateTime.SpecifyKind(item.ThoiGianNopBai.Value, DateTimeKind.Utc);
        }

        return ds;
    }

    public async Task DeleteLichThiAsync(int id)
    {
        var entity = await _context.LichThis.FindAsync(id)
                     ?? throw new KeyNotFoundException("Không tìm thấy lịch thi");
        _context.LichThis.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<HashSet<int>> GetLichThiDuocPhanCongAsync(string userId)
    {
        return (await _context.GiamThiLichThis
                .Where(x => x.ApplicationUserId == userId)
                .Select(x => x.LichThiId)
                .ToListAsync())
            .ToHashSet();
    }

    public async Task<List<GiamThiVM>> GetGiamThiAsync(int lichThiId)
    {
        return await _context.GiamThiLichThis
            .Where(x => x.LichThiId == lichThiId)
            .OrderBy(x => x.ApplicationUser!.HoTen)
            .Select(x => new GiamThiVM
            {
                UserId = x.ApplicationUserId,
                HoTen = x.ApplicationUser!.HoTen,
                Email = x.ApplicationUser!.Email ?? "",
                DangHoatDong = x.ApplicationUser!.DangHoatDong,
                PhongThiId = x.PhongThiId,
                MaPhong = x.PhongThi != null ? x.PhongThi.MaPhong : null
            })
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<List<GiamThiVM>> GetUngVienGiamThiAsync()
    {
        return await (from u in _context.Users
                join ur in _context.UserRoles on u.Id equals ur.UserId
                join r in _context.Roles on ur.RoleId equals r.Id
                where r.Name == SD.Role_Examiner && u.DangHoatDong
                orderby u.HoTen
                select new GiamThiVM { UserId = u.Id, HoTen = u.HoTen, Email = u.Email ?? "", DangHoatDong = true })
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<string?> LuuGiamThiAsync(int lichThiId, IReadOnlyDictionary<string, int?> phanCong)
    {
        var cu = await _context.GiamThiLichThis.Where(x => x.LichThiId == lichThiId).ToListAsync();
        var them = phanCong.Keys.Where(id => cu.All(x => x.ApplicationUserId != id)).ToList();

        var hopLe = (await GetUngVienGiamThiAsync()).Select(x => x.UserId).ToHashSet();
        if (them.Any(id => !hopLe.Contains(id)))
        {
            return "Có tài khoản không còn vai trò Giám thị hoặc đã bị khóa. Vui lòng chọn lại.";
        }
        var phongCuaLich = (await PhongCuaLichAsync(lichThiId)).Select(p => p.Id).ToHashSet();
        if (phanCong.Values.Any(p => p != null && !phongCuaLich.Contains(p.Value)))
        {
            return "Phòng được chọn không thuộc lịch thi này";
        }
        var lich = await _context.LichThis.AsNoTracking().FirstAsync(l => l.Id == lichThiId);
        var trung = await TrungGiamThiAsync(
            LichTrungKhung(lichThiId, lich.ThoiGianBatDau, lich.ThoiGianKetThuc), them);
        if (trung.Count > 0)
        {
            return string.Join(". ", trung);
        }

        _context.GiamThiLichThis.RemoveRange(cu.Where(x => !phanCong.ContainsKey(x.ApplicationUserId)));
        foreach (var g in cu.Where(x => phanCong.ContainsKey(x.ApplicationUserId)))
        {
            g.PhongThiId = phanCong[g.ApplicationUserId];
        }
        _context.GiamThiLichThis.AddRange(them.Select(id =>
            new GiamThiLichThi { LichThiId = lichThiId, ApplicationUserId = id, PhongThiId = phanCong[id] }));
        await _context.SaveChangesAsync();
        return null;
    }
}
