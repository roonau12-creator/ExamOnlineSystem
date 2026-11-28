using System.Globalization;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

public partial class ChamThiService : IChamThiService
{
    private const int KyTuNhanXetToiDa = 2000;

    private readonly ApplicationDbContext _context;
    private readonly IKetQuaThiService _ketQuaThiService;

    public ChamThiService(ApplicationDbContext context, IKetQuaThiService ketQuaThiService)
    {
        _context = context;
        _ketQuaThiService = ketQuaThiService;
    }

    public async Task<HashSet<int>> GetLichDuocChamAsync(string userId) =>
        (await _context.LichThis
            .Where(l => l.GiaoVien!.ApplicationUserId == userId ||
                        _context.GiamKhaoLichThis.Any(g => g.LichThiId == l.Id && g.ApplicationUserId == userId))
            .Select(l => l.Id)
            .ToListAsync())
        .ToHashSet();

    public async Task<bool> LaGiangVienPhuTrachAsync(int lichThiId, string userId) =>
        await _context.LichThis.AnyAsync(l => l.Id == lichThiId && l.GiaoVien!.ApplicationUserId == userId);

    public async Task<(int? LichThiId, string? TenFile)> GetHinhAnhAsync(int cauHoiLanThiId)
    {
        var x = await _context.CauHoiLanThis
            .Where(c => c.Id == cauHoiLanThiId)
            .Select(c => new { c.LanThi!.SinhVienDuThi!.LichThiId, c.CauHoiGoc!.HinhAnh })
            .FirstOrDefaultAsync();
        return (x?.LichThiId, x?.HinhAnh);
    }

    public async Task<List<LichChamItemVM>> GetDanhSachAsync(HashSet<int>? chiLich)
    {
        var q = _context.LichThis.Where(l => l.TinhTrang == TinhTrangLichThi.CongBo &&
                                             _context.LanThis.Any(x => x.SinhVienDuThi!.LichThiId == l.Id && x.TrangThai != 0));
        if (chiLich != null)
        {
            var ids = chiLich.ToList();
            q = q.Where(l => ids.Contains(l.Id));
        }

        var ds = await q
            .OrderByDescending(l => l.ThoiGianKetThuc)
            .Select(l => new LichChamItemVM
            {
                LichThiId = l.Id,
                TenLichThi = l.TenLichThi,
                TenMonHoc = l.DeThi!.MonHoc.TenMonHoc,
                ThoiGianKetThuc = l.ThoiGianKetThuc,
                NgayXacNhan = l.NgayXacNhanKetQua,
                SoBaiDaNop = _context.LanThis.Count(x => x.SinhVienDuThi!.LichThiId == l.Id && x.TrangThai != 0),
                // Chờ chấm: có câu tự luận đã trả lời mà chưa có điểm
                SoBaiChoCham = _context.LanThis.Count(x => x.SinhVienDuThi!.LichThiId == l.Id && x.TrangThai != 0 &&
                    _context.BaiLams.Any(b => b.LanThiId == x.Id && b.CauHoiLanThi!.LoaiCauHoi == LoaiCauHoiMa.TuLuan &&
                                              b.NoiDungTraLoi != null && b.NoiDungTraLoi != "" && b.Diem == null)),
                SoPhucKhaoCho = _context.PhucKhaos.Count(p => p.LanThi!.SinhVienDuThi!.LichThiId == l.Id &&
                                                              p.TrangThai != PhucKhao.ChapNhan &&
                                                              p.TrangThai != PhucKhao.TuChoi)
            })
            .AsNoTracking()
            .ToListAsync();
        foreach (var l in ds)
        {
            l.ThoiGianKetThuc = Utc(l.ThoiGianKetThuc);
            l.NgayXacNhan = Utc(l.NgayXacNhan);
        }
        return ds;
    }

    public async Task<LichChamVM?> GetLichAsync(int lichThiId)
    {
        var lt = await _context.LichThis
            .Where(l => l.Id == lichThiId)
            .Select(l => new LichChamVM
            {
                LichThiId = l.Id,
                TenLichThi = l.TenLichThi,
                TenMonHoc = l.DeThi!.MonHoc.TenMonHoc,
                ThoiGianKetThuc = l.ThoiGianKetThuc,
                NgayXacNhan = l.NgayXacNhanKetQua,
                NguoiXacNhan = l.NguoiXacNhan
            })
            .AsNoTracking()
            .FirstOrDefaultAsync();
        if (lt == null)
        {
            return null;
        }
        lt.ThoiGianKetThuc = Utc(lt.ThoiGianKetThuc);
        lt.NgayXacNhan = Utc(lt.NgayXacNhan);
        lt.DangThi = lt.ThoiGianKetThuc > DateTime.UtcNow;

        lt.Bais = await _context.LanThis
            .Where(x => x.SinhVienDuThi!.LichThiId == lichThiId && x.TrangThai != 0)
            .OrderBy(x => x.SinhVienDuThi!.SinhVien!.MaSinhVien).ThenBy(x => x.LanThu)
            .Select(x => new BaiChamItemVM
            {
                LanThiId = x.Id,
                MaSinhVien = x.SinhVienDuThi!.SinhVien!.MaSinhVien,
                HoTen = x.SinhVienDuThi.SinhVien.HoTen,
                SoBaoDanh = x.SinhVienDuThi.SoBaoDanh,
                LanThu = x.LanThu,
                TrangThai = x.TrangThai,
                ThoiGianNopBai = x.ThoiGianNopBai,
                Diem = x.Diem,
                SoCauTuLuan = _context.BaiLams.Count(b => b.LanThiId == x.Id &&
                    b.CauHoiLanThi!.LoaiCauHoi == LoaiCauHoiMa.TuLuan && b.NoiDungTraLoi != null && b.NoiDungTraLoi != ""),
                SoCauChuaCham = _context.BaiLams.Count(b => b.LanThiId == x.Id &&
                    b.CauHoiLanThi!.LoaiCauHoi == LoaiCauHoiMa.TuLuan && b.NoiDungTraLoi != null && b.NoiDungTraLoi != "" &&
                    b.Diem == null)
            })
            .AsNoTracking()
            .ToListAsync();
        foreach (var b in lt.Bais)
        {
            b.ThoiGianNopBai = Utc(b.ThoiGianNopBai);
        }

        lt.PhucKhaos = await _context.PhucKhaos
            .Where(p => p.LanThi!.SinhVienDuThi!.LichThiId == lichThiId)
            .OrderBy(p => p.TrangThai == PhucKhao.ChapNhan || p.TrangThai == PhucKhao.TuChoi).ThenBy(p => p.NgayGui)
            .Select(p => new PhucKhaoItemVM
            {
                Id = p.Id,
                LanThiId = p.LanThiId,
                MaSinhVien = p.LanThi!.SinhVienDuThi!.SinhVien!.MaSinhVien,
                HoTen = p.LanThi.SinhVienDuThi.SinhVien.HoTen,
                LanThu = p.LanThi.LanThu,
                LyDo = p.LyDo,
                NgayGui = p.NgayGui,
                TrangThai = p.TrangThai,
                PhanHoi = p.PhanHoi,
                DiemTruoc = p.DiemTruoc,
                DiemSau = p.DiemSau,
                TenNguoiXuLy = p.TenNguoiXuLy,
                TenNguoiTiepNhan = p.TenNguoiTiepNhan
            })
            .AsNoTracking()
            .ToListAsync();
        foreach (var p in lt.PhucKhaos)
        {
            p.NgayGui = Utc(p.NgayGui);
        }

        lt.SoBaiDaNop = lt.Bais.Count;
        lt.SoBaiChoCham = lt.Bais.Count(b => b.SoCauChuaCham > 0);
        lt.SoPhucKhaoCho = lt.PhucKhaos.Count(p => PhucKhao.DangMo(p.TrangThai));
        lt.SoBaiDangLam = await _context.LanThis.CountAsync(x => x.SinhVienDuThi!.LichThiId == lichThiId && x.TrangThai == 0);
        return lt;
    }

    public async Task<int?> GetLichThiIdAsync(int lanThiId) =>
        await _context.LanThis
            .Where(x => x.Id == lanThiId)
            .Select(x => (int?)x.SinhVienDuThi!.LichThiId)
            .FirstOrDefaultAsync();

    public async Task<BaiChamVM?> GetBaiAsync(int lanThiId)
    {
        var bai = await _ketQuaThiService.GetBaiThiAsync(lanThiId);
        if (bai == null)
        {
            return null;
        }
        var vm = new BaiChamVM
        {
            Bai = bai,
            NgayXacNhan = Utc(await _context.LichThis
                .Where(l => l.Id == bai.LichThiId)
                .Select(l => l.NgayXacNhanKetQua)
                .FirstOrDefaultAsync()),
            PhucKhao = await _context.PhucKhaos.AsNoTracking().FirstOrDefaultAsync(p => p.LanThiId == lanThiId),
            LichSu = await _context.LichSuDiems
                .Include(x => x.CauHoiLanThi)
                .Where(x => x.LanThiId == lanThiId)
                .OrderByDescending(x => x.ThoiDiem).ThenBy(x => x.CauHoiLanThi!.ThuTu)
                .AsNoTracking()
                .ToListAsync()
        };
        var lich = await GetLichAsync(bai.LichThiId);
        var choCham = lich!.Bais.Where(b => b.SoCauChuaCham > 0 && b.LanThiId != lanThiId).ToList();
        vm.BaiTiepTheoId = choCham.FirstOrDefault()?.LanThiId;
        return vm;
    }

    public async Task<(bool Success, string Message)> LuuDiemAsync(int lanThiId, IReadOnlyList<ChamCauVM> cacCau,
        string? lyDo, string nguoiChamId, string tenNguoiCham)
    {
        var lan = await LayLanThiAsync(lanThiId);
        if (lan == null)
        {
            return (false, "Không tìm thấy bài thi");
        }
        if (lan.TrangThai == 0)
        {
            return (false, "Bài đang làm nên chưa chấm được");
        }
        if (lan.SinhVienDuThi!.LichThi!.NgayXacNhanKetQua != null)
        {
            return (false, "Kết quả đã xác nhận nên điểm bị khóa");
        }

        var (loi, soThayDoi) = await ApDiemAsync(lan, cacCau, lyDo, false, nguoiChamId, tenNguoiCham);
        if (loi != null)
        {
            return (false, loi);
        }
        await CapNhatTongDiemAsync(lan);
        return (true, soThayDoi == 0
            ? "Không có thay đổi về điểm"
            : lan.Diem == null
                ? $"Đã lưu {soThayDoi} câu. Bài còn câu chưa chấm"
                : $"Đã lưu. Tổng điểm của bài: {lan.Diem:0.##}");
    }

    // Ghi điểm, nhận xét và lịch sử; trả về lý do nếu dữ liệu không hợp lệ (khi đó không ghi gì)
    private async Task<(string? Loi, int SoThayDoi)> ApDiemAsync(LanThi lan, IReadOnlyList<ChamCauVM> cacCau, string? lyDo,
        bool phucKhao, string nguoiChamId, string tenNguoiCham)
    {
        lyDo = string.IsNullOrWhiteSpace(lyDo) ? null : lyDo.Trim();
        if (lyDo?.Length > 500 && !phucKhao)
        {
            return ("Lý do sửa điểm tối đa 500 ký tự", 0);
        }

        var (loi, thayDoi, baiLams) = await DocDiemAsync(lan.Id, cacCau);
        if (loi != null)
        {
            return (loi, 0);
        }

        // Điểm đang tính cho câu chưa có dòng BaiLam (bỏ trống) là chưa có
        var doiDiem = thayDoi.Where(x => x.Diem != null && x.Diem != baiLams.GetValueOrDefault(x.Cau.Id)?.Diem).ToList();
        if (lyDo == null && doiDiem.Any(x => baiLams.GetValueOrDefault(x.Cau.Id)?.Diem != null))
        {
            return ("Bạn đang đổi điểm đã chấm, vui lòng nhập lý do", 0);
        }

        var bayGio = DateTime.UtcNow;
        foreach (var (cau, diem, nhanXet) in thayDoi)
        {
            baiLams.TryGetValue(cau.Id, out var baiLam);
            if (baiLam == null)
            {
                if (diem == null && nhanXet == null)
                {
                    continue;
                }
                baiLam = new BaiLam { LanThiId = lan.Id, CauHoiLanThiId = cau.Id };
                _context.BaiLams.Add(baiLam);
            }
            if (diem != null && diem != baiLam.Diem)
            {
                _context.LichSuDiems.Add(new LichSuDiem
                {
                    LanThiId = lan.Id,
                    CauHoiLanThiId = cau.Id,
                    DiemCu = baiLam.Diem,
                    DiemMoi = diem.Value,
                    LyDo = lyDo?.Length > 500 ? lyDo[..500] : lyDo,
                    PhucKhao = phucKhao,
                    NguoiChamId = nguoiChamId,
                    TenNguoiCham = tenNguoiCham,
                    ThoiDiem = bayGio
                });
                baiLam.Diem = diem;
            }
            baiLam.NhanXet = nhanXet;
            baiLam.NgayCapNhat = bayGio;
        }
        await _context.SaveChangesAsync();
        return (null, doiDiem.Count);
    }

    // Đọc điểm, nhận xét nhập cho các câu của một lượt thi và kiểm tra hợp lệ (chưa ghi gì)
    private async Task<(string? Loi, List<(CauHoiLanThi Cau, decimal? Diem, string? NhanXet)> Nhap,
        Dictionary<int, BaiLam> BaiLams)> DocDiemAsync(int lanThiId, IReadOnlyList<ChamCauVM> cacCau)
    {
        var cauHois = await _context.CauHoiLanThis.Where(c => c.LanThiId == lanThiId).ToDictionaryAsync(c => c.Id);
        var baiLams = await _context.BaiLams.Where(b => b.LanThiId == lanThiId).ToDictionaryAsync(b => b.CauHoiLanThiId);
        var ds = new List<(CauHoiLanThi Cau, decimal? Diem, string? NhanXet)>();
        foreach (var nhap in cacCau.GroupBy(c => c.CauHoiLanThiId).Select(g => g.Last()))
        {
            if (!cauHois.TryGetValue(nhap.CauHoiLanThiId, out var cau))
            {
                return ("Có câu hỏi không thuộc bài thi này", ds, baiLams);
            }
            decimal? diem = null;
            if (!string.IsNullOrWhiteSpace(nhap.Diem))
            {
                if (!decimal.TryParse(nhap.Diem.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                        CultureInfo.InvariantCulture, out var d) || d < 0 || d > cau.Diem || decimal.Round(d, 2) != d)
                {
                    return ($"Câu {cau.ThuTu}: điểm phải từ 0 đến {cau.Diem:0.##}, tối đa 2 chữ số thập phân", ds, baiLams);
                }
                diem = d;
            }
            var nhanXet = string.IsNullOrWhiteSpace(nhap.NhanXet) ? null : nhap.NhanXet.Trim();
            if (nhanXet?.Length > KyTuNhanXetToiDa)
            {
                return ($"Câu {cau.ThuTu}: nhận xét tối đa {KyTuNhanXetToiDa} ký tự", ds, baiLams);
            }
            ds.Add((cau, diem, nhanXet));
        }
        return (null, ds, baiLams);
    }

    // Tính lại điểm của lượt thi và điểm chính thức (cao nhất) của sinh viên trong lịch thi
    private async Task CapNhatTongDiemAsync(LanThi lan)
    {
        var cacCau = await _context.CauHoiLanThis
            .Where(c => c.LanThiId == lan.Id)
            .Select(c => new
            {
                c.LoaiCauHoi,
                BaiLam = _context.BaiLams.Where(b => b.CauHoiLanThiId == c.Id)
                    .Select(b => new { b.NoiDungTraLoi, b.Diem })
                    .FirstOrDefault()
            })
            .ToListAsync();
        lan.Diem = QuyTacChamDiem.TongDiem(cacCau.Select(c => (
            c.LoaiCauHoi == LoaiCauHoiMa.TuLuan,
            !string.IsNullOrEmpty(c.BaiLam?.NoiDungTraLoi),
            c.BaiLam?.Diem)));

        var diemLuotKhac = await _context.LanThis
            .Where(l => l.SinhVienDuThiId == lan.SinhVienDuThiId && l.Id != lan.Id)
            .MaxAsync(l => l.Diem);
        lan.SinhVienDuThi!.Diem = new[] { diemLuotKhac, lan.Diem }.Max();
        await _context.SaveChangesAsync();
    }

    public async Task<(bool Success, string Message)> XacNhanAsync(int lichThiId, string tenNguoiXacNhan)
    {
        var xem = await GetLichAsync(lichThiId);
        var lt = await _context.LichThis.FirstOrDefaultAsync(l => l.Id == lichThiId);
        if (xem == null || lt == null || lt.TinhTrang != TinhTrangLichThi.CongBo)
        {
            return (false, "Chỉ xác nhận được lịch thi đã công bố");
        }
        if (lt.NgayXacNhanKetQua != null)
        {
            return (false, "Kết quả đã được xác nhận");
        }
        if (xem.LyDoChuaXacNhanDuoc is { } lyDo)
        {
            return (false, "Chưa xác nhận được: " + lyDo);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        // Bài chưa có tổng điểm dù không còn câu nào chờ chấm (vd chỉ có câu tự luận bỏ trống)
        var chuaCoDiem = await _context.LanThis
            .Include(x => x.SinhVienDuThi)
            .Where(x => x.SinhVienDuThi!.LichThiId == lichThiId && x.TrangThai != 0 && x.Diem == null)
            .ToListAsync();
        foreach (var lan in chuaCoDiem)
        {
            await CapNhatTongDiemAsync(lan);
        }
        lt.NgayXacNhanKetQua = DateTime.UtcNow;
        lt.NguoiXacNhan = tenNguoiXacNhan;
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return (true, $"Đã xác nhận kết quả. Sinh viên xem được điểm và gửi phúc khảo trong {PhucKhao.SoNgayNhan} ngày");
    }

    public async Task<(bool Success, string Message)> HuyXacNhanAsync(int lichThiId)
    {
        var lt = await _context.LichThis.FirstOrDefaultAsync(l => l.Id == lichThiId);
        if (lt?.NgayXacNhanKetQua == null)
        {
            return (false, "Kết quả chưa được xác nhận");
        }
        lt.NgayXacNhanKetQua = null;
        lt.NguoiXacNhan = null;
        await _context.SaveChangesAsync();
        return (true, "Đã hủy xác nhận. Điểm được mở khóa và tạm ẩn với sinh viên");
    }

    public async Task<(bool Success, string Message)> GuiPhucKhaoAsync(int sinhVienId, int lanThiId, string? lyDo)
    {
        var lan = await LayLanThiAsync(lanThiId);
        if (lan?.SinhVienDuThi?.SinhVienId != sinhVienId || lan.TrangThai == 0)
        {
            return (false, "Không tìm thấy bài thi của bạn");
        }
        var xacNhan = Utc(lan.SinhVienDuThi.LichThi!.NgayXacNhanKetQua);
        if (xacNhan == null)
        {
            return (false, "Kết quả chưa được công bố");
        }
        if (DateTime.UtcNow > xacNhan.Value.AddDays(PhucKhao.SoNgayNhan))
        {
            return (false, $"Đã hết hạn phúc khảo ({PhucKhao.SoNgayNhan} ngày kể từ khi công bố)");
        }
        lyDo = lyDo?.Trim();
        if (string.IsNullOrEmpty(lyDo) || lyDo.Length > 1000)
        {
            return (false, "Vui lòng nhập lý do phúc khảo (tối đa 1000 ký tự)");
        }
        if (await _context.PhucKhaos.AnyAsync(p => p.LanThiId == lanThiId))
        {
            return (false, "Bạn đã gửi phúc khảo cho lượt thi này");
        }
        _context.PhucKhaos.Add(new PhucKhao { LanThiId = lanThiId, LyDo = lyDo, DiemTruoc = lan.Diem });
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return (false, "Bạn đã gửi phúc khảo cho lượt thi này"); // bấm hai lần
        }
        return (true, "Đã gửi yêu cầu phúc khảo. Kết quả xử lý sẽ hiện tại trang này");
    }

    public async Task<(DateTime? NgayXacNhan, List<PhucKhaoCuaToiVM> Luots)> GetPhucKhaoCuaSinhVienAsync(
        int sinhVienId, int lichThiId)
    {
        var xacNhan = Utc(await _context.SinhVienDuThis
            .Where(x => x.SinhVienId == sinhVienId && x.LichThiId == lichThiId)
            .Select(x => x.LichThi!.NgayXacNhanKetQua)
            .FirstOrDefaultAsync());
        if (xacNhan == null)
        {
            return (null, new List<PhucKhaoCuaToiVM>());
        }
        var luots = await _context.LanThis
            .Where(l => l.SinhVienDuThi!.SinhVienId == sinhVienId && l.SinhVienDuThi.LichThiId == lichThiId &&
                        l.TrangThai != 0)
            .OrderBy(l => l.LanThu)
            .Select(l => new PhucKhaoCuaToiVM { LanThiId = l.Id, LanThu = l.LanThu, Diem = l.Diem })
            .AsNoTracking()
            .ToListAsync();
        var ids = luots.Select(l => l.LanThiId).ToList();
        var dons = await DonCuaSinhVien(_context.PhucKhaos.Where(p => ids.Contains(p.LanThiId))).ToListAsync();
        dons.ForEach(ChuanHoa);
        foreach (var l in luots)
        {
            l.YeuCau = dons.FirstOrDefault(d => d.LanThiId == l.LanThiId);
        }
        return (xacNhan, luots);
    }

    public async Task<List<GiamThiVM>> GetGiamKhaoAsync(int lichThiId) =>
        await _context.GiamKhaoLichThis
            .Where(x => x.LichThiId == lichThiId)
            .OrderBy(x => x.ApplicationUser!.HoTen)
            .Select(x => new GiamThiVM
            {
                UserId = x.ApplicationUserId,
                HoTen = x.ApplicationUser!.HoTen,
                Email = x.ApplicationUser!.Email ?? "",
                DangHoatDong = x.ApplicationUser!.DangHoatDong
            })
            .AsNoTracking()
            .ToListAsync();

    public async Task<List<GiamThiVM>> GetUngVienGiamKhaoAsync() =>
        await (from u in _context.Users
                join ur in _context.UserRoles on u.Id equals ur.UserId
                join r in _context.Roles on ur.RoleId equals r.Id
                where r.Name == SD.Role_Grader && u.DangHoatDong
                orderby u.HoTen
                select new GiamThiVM { UserId = u.Id, HoTen = u.HoTen, Email = u.Email ?? "", DangHoatDong = true })
            .AsNoTracking()
            .ToListAsync();

    public async Task<bool> LuuGiamKhaoAsync(int lichThiId, IEnumerable<string> userIds)
    {
        var moi = userIds.Where(id => !string.IsNullOrWhiteSpace(id)).ToHashSet();
        var cu = await _context.GiamKhaoLichThis.Where(x => x.LichThiId == lichThiId).ToListAsync();
        var them = moi.Where(id => cu.All(x => x.ApplicationUserId != id)).ToList();
        var hopLe = (await GetUngVienGiamKhaoAsync()).Select(x => x.UserId).ToHashSet();
        if (them.Any(id => !hopLe.Contains(id)))
        {
            return false;
        }
        _context.GiamKhaoLichThis.RemoveRange(cu.Where(x => !moi.Contains(x.ApplicationUserId)));
        _context.GiamKhaoLichThis.AddRange(them.Select(id =>
            new GiamKhaoLichThi { LichThiId = lichThiId, ApplicationUserId = id }));
        await _context.SaveChangesAsync();
        return true;
    }

    private async Task<LanThi?> LayLanThiAsync(int lanThiId) =>
        await _context.LanThis
            .Include(l => l.SinhVienDuThi)!.ThenInclude(d => d!.LichThi)
            .FirstOrDefaultAsync(l => l.Id == lanThiId);

    // Giờ trong DB là UTC
    private static DateTime Utc(DateTime t) => DateTime.SpecifyKind(t, DateTimeKind.Utc);
    private static DateTime? Utc(DateTime? t) => t == null ? null : Utc(t.Value);
}
