using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

public class ThongBaoService : IThongBaoService
{
    // Nhắc lịch thi trước giờ thi ngần này
    private static readonly TimeSpan NhacTruoc = TimeSpan.FromHours(24);
    // Kết quả / phúc khảo cũ hơn ngần này thì không sinh thông báo nữa
    private static readonly TimeSpan CuaSoSuKien = TimeSpan.FromDays(30);

    private readonly ApplicationDbContext _context;

    public ThongBaoService(ApplicationDbContext context)
    {
        _context = context;
    }

    private IQueryable<ThongBao> CuaToi(string userId) =>
        _context.ThongBaos.Where(t => t.ApplicationUserId == userId && !t.DaXoa);

    private static IQueryable<ThongBaoItemVM> ChieuItem(IQueryable<ThongBao> q) => q
        .OrderByDescending(t => t.NgayTao).ThenByDescending(t => t.Id)
        .Select(t => new ThongBaoItemVM
        {
            Id = t.Id,
            Loai = t.Loai,
            TieuDe = t.TieuDe,
            NoiDung = t.NoiDung,
            DuongDan = t.DuongDan,
            NgayTao = t.NgayTao,
            DaDoc = t.NgayDoc != null
        });

    public async Task<ThongBaoTrangVM> GetTrangAsync(string userId, BoLocThongBao loc)
    {
        var vm = new ThongBaoTrangVM { Loc = loc };
        var q = CuaToi(userId);

        vm.SoChuaDoc = await q.CountAsync(t => t.NgayDoc == null);
        vm.DemTheoLoai = await q.GroupBy(t => t.Loai)
            .Select(g => new { g.Key, SoLuong = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.SoLuong);

        if (loc.Loai is { } loai)
        {
            q = q.Where(t => t.Loai == loai);
        }
        if (loc.ChuaDoc)
        {
            q = q.Where(t => t.NgayDoc == null);
        }
        if (!string.IsNullOrWhiteSpace(loc.TuKhoa))
        {
            var tu = loc.TuKhoa.Trim();
            q = q.Where(t => t.TieuDe.Contains(tu) || t.NoiDung.Contains(tu));
        }

        vm.TongSo = await q.CountAsync();
        loc.Trang = Math.Clamp(loc.Trang, 1, vm.SoTrang);
        vm.ThongBaos = await ChieuItem(q)
            .Skip((loc.Trang - 1) * vm.KichThuocTrang)
            .Take(vm.KichThuocTrang)
            .AsNoTracking()
            .ToListAsync();
        return vm;
    }

    public async Task<ChuongThongBaoVM> GetChuongAsync(string userId, int soMoiNhat = 6) => new()
    {
        SoChuaDoc = await DemChuaDocAsync(userId),
        MoiNhat = await ChieuItem(CuaToi(userId)).Take(soMoiNhat).AsNoTracking().ToListAsync()
    };

    public Task<int> DemChuaDocAsync(string userId) =>
        CuaToi(userId).CountAsync(t => t.NgayDoc == null);

    public async Task<(bool TimThay, string? DuongDan)> DanhDauDaDocAsync(string userId, int id)
    {
        var tb = await CuaToi(userId).FirstOrDefaultAsync(t => t.Id == id);
        if (tb == null)
        {
            return (false, null);
        }
        if (tb.NgayDoc == null)
        {
            tb.NgayDoc = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
        return (true, tb.DuongDan);
    }

    public Task<int> DanhDauTatCaDaDocAsync(string userId)
    {
        var bayGio = DateTime.UtcNow;
        return CuaToi(userId).Where(t => t.NgayDoc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.NgayDoc, bayGio));
    }

    public async Task<bool> XoaAsync(string userId, int id) =>
        await CuaToi(userId).Where(t => t.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.DaXoa, true)) > 0;

    public async Task<int> GuiAsync(IEnumerable<string> userIds, int loai, string tieuDe, string noiDung,
        string? duongDan, string? khoa = null)
    {
        var dich = userIds.Where(u => !string.IsNullOrEmpty(u)).Distinct().ToList();
        if (khoa != null)
        {
            var daCo = await _context.ThongBaos
                .Where(t => t.Khoa == khoa && dich.Contains(t.ApplicationUserId))
                .Select(t => t.ApplicationUserId)
                .ToListAsync();
            dich = dich.Except(daCo).ToList();
        }
        var bayGio = DateTime.UtcNow;
        _context.ThongBaos.AddRange(dich.Select(u => new ThongBao
        {
            ApplicationUserId = u,
            Loai = loai,
            TieuDe = CatChuoi(tieuDe, 200),
            NoiDung = CatChuoi(noiDung, 1000),
            DuongDan = duongDan,
            NgayTao = bayGio,
            Khoa = khoa
        }));
        await _context.SaveChangesAsync();
        return dich.Count;
    }

    // ===== Thông báo tự sinh từ dữ liệu thi =====

    private record SuKien(string UserId, string Khoa, int Loai, string TieuDe, string NoiDung, string? DuongDan);

    public async Task<int> DongBoThongBaoThiAsync(DateTime bayGio)
    {
        var suKien = new List<SuKien>();
        var tuLuc = bayGio - CuaSoSuKien;

        // Danh sách dự thi của các lịch còn liên quan (chưa kết thúc, hoặc vừa công bố kết quả)
        var duThi = await _context.SinhVienDuThis
            .Where(x => x.SinhVien!.ApplicationUserId != "" &&
                        x.LichThi!.TinhTrang != TinhTrangLichThi.Nhap &&
                        (x.LichThi.ThoiGianKetThuc > bayGio ||
                         (x.LichThi.NgayXacNhanKetQua != null && x.LichThi.NgayXacNhanKetQua > tuLuc)))
            .Select(x => new
            {
                UserId = x.SinhVien!.ApplicationUserId,
                x.LichThiId,
                x.TrangThai,
                CoLuotThi = _context.LanThis.Any(l => l.SinhVienDuThiId == x.Id && l.TrangThai != 0),
                x.LichThi!.TenLichThi,
                TenMonHoc = x.LichThi.DeThi!.MonHoc.TenMonHoc,
                x.LichThi.TinhTrang,
                x.LichThi.ThoiGianBatDau,
                x.LichThi.ThoiGianKetThuc,
                x.LichThi.NgayXacNhanKetQua,
                x.LichThi.LyDoHuy
            })
            .AsNoTracking()
            .ToListAsync();

        foreach (var x in duThi)
        {
            var link = $"/Customer/LichThi/ChiTiet/{x.LichThiId}";
            var gio = x.ThoiGianBatDau.ToLocalTime().ToString("HH:mm dd/MM/yyyy");
            if (x.TinhTrang == TinhTrangLichThi.DaHuy)
            {
                if (x.ThoiGianKetThuc > bayGio)
                {
                    suKien.Add(new(x.UserId, $"huy:{x.LichThiId}", LoaiThongBao.LichThi,
                        $"Lịch thi đã bị hủy: {x.TenLichThi}",
                        $"Lịch thi môn {x.TenMonHoc} lúc {gio} đã bị hủy." +
                        (string.IsNullOrWhiteSpace(x.LyDoHuy) ? "" : $" Lý do: {x.LyDoHuy}"), link));
                }
                continue;
            }

            if (x.ThoiGianKetThuc > bayGio)
            {
                suKien.Add(new(x.UserId, $"lich:{x.LichThiId}", LoaiThongBao.LichThi,
                    $"Bạn có lịch thi mới: {x.TenLichThi}",
                    $"Môn {x.TenMonHoc}, bắt đầu lúc {gio}. Xem chi tiết phòng thi và quy định trước khi thi.", link));
            }

            if (x.TrangThai == 0 && x.ThoiGianBatDau > bayGio && x.ThoiGianBatDau - bayGio <= NhacTruoc)
            {
                suKien.Add(new(x.UserId, $"nhac:{x.LichThiId}", LoaiThongBao.NhacLich,
                    $"Sắp đến giờ thi: {x.TenLichThi}",
                    $"Bài thi môn {x.TenMonHoc} mở lúc {gio}. Hãy kiểm tra tài khoản và kết nối mạng trước giờ thi.", link));
            }

            if (x.NgayXacNhanKetQua > tuLuc && x.CoLuotThi)
            {
                suKien.Add(new(x.UserId, $"kq:{x.LichThiId}", LoaiThongBao.KetQua,
                    $"Đã có kết quả: {x.TenLichThi}",
                    $"Kết quả môn {x.TenMonHoc} đã được công bố. Bạn có thể xem điểm và gửi phúc khảo trong {PhucKhao.SoNgayNhan} ngày.",
                    link));
            }
        }

        // Tiến trình phúc khảo: báo khi đơn được tiếp nhận và khi có kết quả
        var phucKhao = await _context.PhucKhaos
            .Where(p => (p.TrangThai == PhucKhao.DaTiepNhan || p.TrangThai == PhucKhao.ChapNhan || p.TrangThai == PhucKhao.TuChoi) &&
                        (p.NgayXuLy ?? p.NgayTiepNhan ?? p.NgayGui) > tuLuc &&
                        p.LanThi!.SinhVienDuThi!.SinhVien!.ApplicationUserId != "")
            .Select(p => new
            {
                p.Id,
                p.LanThiId,
                p.TrangThai,
                p.DiemTruoc,
                p.DiemSau,
                UserId = p.LanThi!.SinhVienDuThi!.SinhVien!.ApplicationUserId,
                p.LanThi.SinhVienDuThi.LichThi!.TenLichThi
            })
            .AsNoTracking()
            .ToListAsync();

        foreach (var p in phucKhao)
        {
            var (tieuDe, noiDung) = p.TrangThai switch
            {
                PhucKhao.DaTiepNhan => ($"Đơn phúc khảo đã được tiếp nhận",
                    $"Đơn phúc khảo bài thi {p.TenLichThi} đang được chấm lại."),
                PhucKhao.ChapNhan => ($"Phúc khảo: đã điều chỉnh điểm",
                    $"Bài thi {p.TenLichThi}: điểm được điều chỉnh từ {p.DiemTruoc:0.##} thành {p.DiemSau:0.##}."),
                _ => ($"Phúc khảo: giữ nguyên điểm",
                    $"Bài thi {p.TenLichThi}: sau khi chấm lại, điểm được giữ nguyên.")
            };
            suKien.Add(new(p.UserId, $"pk:{p.Id}:{p.TrangThai}", LoaiThongBao.PhucKhao, tieuDe, noiDung,
                $"/Customer/PhucKhao/Details/{p.LanThiId}"));
        }

        if (suKien.Count == 0)
        {
            return 0;
        }

        // Bỏ những sự kiện đã báo (kể cả thông báo người dùng đã xóa)
        var cacKhoa = suKien.Select(s => s.Khoa).Distinct().ToList();
        var daCo = (await _context.ThongBaos
                .Where(t => t.Khoa != null && cacKhoa.Contains(t.Khoa))
                .Select(t => new { t.ApplicationUserId, t.Khoa })
                .ToListAsync())
            .Select(t => (t.ApplicationUserId, t.Khoa!))
            .ToHashSet();

        var moi = suKien
            .Where(s => !daCo.Contains((s.UserId, s.Khoa)))
            .DistinctBy(s => (s.UserId, s.Khoa))
            .Select(s => new ThongBao
            {
                ApplicationUserId = s.UserId,
                Khoa = s.Khoa,
                Loai = s.Loai,
                TieuDe = CatChuoi(s.TieuDe, 200),
                NoiDung = CatChuoi(s.NoiDung, 1000),
                DuongDan = s.DuongDan,
                NgayTao = bayGio
            })
            .ToList();
        if (moi.Count == 0)
        {
            return 0;
        }
        _context.ThongBaos.AddRange(moi);
        await _context.SaveChangesAsync();
        return moi.Count;
    }

    private static string CatChuoi(string s, int toiDa) => s.Length <= toiDa ? s : s[..(toiDa - 1)] + "…";
}
