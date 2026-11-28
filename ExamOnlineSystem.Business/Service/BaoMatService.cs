using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExamOnlineSystem.Business.Service;

public class BaoMatService : IBaoMatService
{
    private readonly ApplicationDbContext _context;
    private readonly GiamSatIpTracker _tracker;
    private readonly DanhSachChanIp _danhSachChan;
    private readonly GiamSatIpOptions _options;
    private readonly ILogger<BaoMatService> _logger;

    public BaoMatService(ApplicationDbContext context, GiamSatIpTracker tracker, DanhSachChanIp danhSachChan,
        IOptions<GiamSatIpOptions> options, ILogger<BaoMatService> logger)
    {
        _context = context;
        _tracker = tracker;
        _danhSachChan = danhSachChan;
        _options = options.Value;
        _logger = logger;
    }

    public async Task LuuCanhBaoAsync()
    {
        var moi = _tracker.LayCanhBaoChuaLuu();
        if (moi.Count == 0)
        {
            return;
        }

        try
        {
            foreach (var c in moi)
            {
                var cu = await _context.CanhBaoIps.FirstOrDefaultAsync(x =>
                    x.IpAddress == c.IpAddress && x.Loai == c.Loai && x.BatDau == c.BatDau);
                if (cu == null)
                {
                    _context.CanhBaoIps.Add(c);
                }
                else
                {
                    cu.CaoNhat = Math.Max(cu.CaoNhat, c.CaoNhat);
                    cu.LanCuoi = c.LanCuoi > cu.LanCuoi ? c.LanCuoi : cu.LanCuoi;
                }
            }
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _context.ChangeTracker.Clear();
            _tracker.DanhDauChuaLuu(moi);
            _logger.LogWarning(ex, "Không lưu được {SoCanhBao} cảnh báo IP", moi.Count);
        }
    }

    public async Task GhiNhanDangNhapThatBaiAsync(string ip, string email, LyDoDangNhapThatBai lyDo,
        string userAgent)
    {
        // Đếm trước: cảnh báo dò mật khẩu không phụ thuộc việc ghi được lịch sử hay không
        _tracker.GhiNhan(ip, LoaiCanhBaoIp.DoMatKhau);

        _context.DangNhapThatBais.Add(new DangNhapThatBai
        {
            ThoiGian = DateTime.UtcNow,
            IpAddress = ip,
            Email = CatBot(email.Trim(), 256),
            LyDo = lyDo,
            UserAgent = CatBot(userAgent, 512)
        });
        await _context.SaveChangesAsync();
    }

    public async Task<CanhBaoTrangVM> GetCanhBaoAsync(int soGio)
    {
        await LuuCanhBaoAsync();

        soGio = KhoangBaoMat.ChuanHoa(soGio);
        var bayGio = DateTime.UtcNow;
        var tu = bayGio.AddHours(-soGio);
        var ds = await _context.CanhBaoIps.AsNoTracking()
            .Where(c => c.LanCuoi >= tu)
            .OrderByDescending(c => c.LanCuoi)
            .ToListAsync();
        var daChan = await IpDangBiChanAsync(bayGio);

        return new CanhBaoTrangVM
        {
            SoGio = soGio,
            CapNhatLuc = bayGio,
            Nguongs = Enum.GetValues<LoaiCanhBaoIp>()
                .Select(loai => new NguongCanhBaoVM
                {
                    Loai = loai,
                    SoLuong = _options.Nguong(loai).SoLuong,
                    SoGiay = _options.Nguong(loai).SoGiay,
                    SoIp = ds.Where(c => c.Loai == loai).Select(c => c.IpAddress).Distinct().Count()
                })
                .ToList(),
            CanhBaos = ds
                .Select(c => new CanhBaoDongVM
                {
                    DiaChi = c.IpAddress,
                    Loai = c.Loai,
                    BatDau = c.BatDau,
                    LanCuoi = c.LanCuoi,
                    CaoNhat = c.CaoNhat,
                    SoGiay = c.SoGiay,
                    DangDienRa = (bayGio - c.LanCuoi).TotalSeconds <= c.SoGiay,
                    DaChan = daChan.Contains(c.IpAddress)
                })
                .ToList()
        };
    }

    public async Task<int> DemIpCanhBaoAsync()
    {
        try
        {
            var bayGio = DateTime.UtcNow;
            var tu = bayGio.AddHours(-24);
            return await _context.CanhBaoIps
                .Where(c => c.LanCuoi >= tu && !_context.IpBiChans.Any(x =>
                    x.IpAddress == c.IpAddress && (x.HetHanLuc == null || x.HetHanLuc > bayGio)))
                .Select(c => c.IpAddress)
                .Distinct()
                .CountAsync();
        }
        catch (Exception ex)
        {
            // Huy hiệu nằm trên menu của mọi trang quản trị, lỗi ở đây không được làm hỏng trang
            _logger.LogWarning(ex, "Không đếm được cảnh báo IP");
            return 0;
        }
    }

    public async Task<DangNhapThatBaiTrangVM> GetDangNhapThatBaiAsync(int soGio, string? diaChiIp,
        int soLanToiThieu)
    {
        soGio = KhoangBaoMat.ChuanHoa(soGio);
        soLanToiThieu = Math.Max(1, soLanToiThieu);
        diaChiIp = string.IsNullOrWhiteSpace(diaChiIp) ? null : diaChiIp.Trim();

        var bayGio = DateTime.UtcNow;
        var tu = bayGio.AddHours(-soGio);
        var ds = _context.DangNhapThatBais.AsNoTracking().Where(x => x.ThoiGian >= tu);
        if (diaChiIp != null)
        {
            ds = ds.Where(x => x.IpAddress == diaChiIp);
        }

        var nhieuLan = await ds
            .GroupBy(x => x.IpAddress)
            .Where(g => g.Count() >= soLanToiThieu)
            .Select(g => new IpThuDangNhapVM
            {
                DiaChi = g.Key,
                SoLan = g.Count(),
                SoEmail = g.Select(x => x.Email).Distinct().Count(),
                LanDau = g.Min(x => x.ThoiGian),
                LanCuoi = g.Max(x => x.ThoiGian)
            })
            .ToListAsync();
        var daChan = await IpDangBiChanAsync(bayGio);
        foreach (var ip in nhieuLan)
        {
            ip.DaChan = daChan.Contains(ip.DiaChi);
        }

        return new DangNhapThatBaiTrangVM
        {
            SoGio = soGio,
            DiaChiIp = diaChiIp,
            SoLanToiThieu = soLanToiThieu,
            CapNhatLuc = bayGio,
            TongLan = await ds.CountAsync(),
            SoIp = await ds.Select(x => x.IpAddress).Distinct().CountAsync(),
            SoEmail = await ds.Select(x => x.Email).Distinct().CountAsync(),
            IpNhieuLan = nhieuLan.OrderByDescending(x => x.SoLan).ThenByDescending(x => x.LanCuoi).ToList(),
            Luots = await ds
                .OrderByDescending(x => x.ThoiGian)
                .ThenByDescending(x => x.Id)
                .Take(DangNhapThatBaiTrangVM.SoDongToiDa)
                .ToListAsync()
        };
    }

    public async Task<IpBiChanTrangVM> GetIpBiChanAsync(string? diaChiIp, string ipCuaBan) => new()
    {
        DiaChiIp = diaChiIp?.Trim(),
        IpCuaBan = ipCuaBan,
        CapNhatLuc = DateTime.UtcNow,
        DanhSach = await _context.IpBiChans.AsNoTracking().OrderByDescending(x => x.ChanLuc).ToListAsync()
    };

    public async Task<(bool ThanhCong, string ThongBao)> ChanIpAsync(string? diaChiIp, string? lyDo, int soGio,
        string nguoiChan, string ipCuaBan)
    {
        if (!ChuanHoaIp.TryDoc(diaChiIp, out var ip))
        {
            return (false, "Địa chỉ IP không hợp lệ");
        }
        if (ChuanHoaIp.LaMayChu(ip))
        {
            return (false, "Không thể chặn địa chỉ của chính máy chủ");
        }
        if (ip == ipCuaBan)
        {
            return (false, "Đây là địa chỉ IP bạn đang dùng, chặn nó bạn sẽ không vào được website");
        }
        if (!IpBiChanTrangVM.ThoiHan.Any(t => t.SoGio == soGio))
        {
            return (false, "Thời hạn chặn không hợp lệ");
        }

        var bayGio = DateTime.UtcNow;
        var dong = await _context.IpBiChans.FirstOrDefaultAsync(x => x.IpAddress == ip);
        if (dong == null)
        {
            dong = new IpBiChan { IpAddress = ip };
            _context.IpBiChans.Add(dong);
        }
        dong.LyDo = CatBot(lyDo?.Trim() ?? "", 500);
        dong.ChanLuc = bayGio;
        dong.HetHanLuc = soGio == 0 ? null : bayGio.AddHours(soGio);
        dong.NguoiChan = CatBot(nguoiChan, 256);
        await _context.SaveChangesAsync();
        await _danhSachChan.LamMoiAsync();

        _logger.LogInformation("{NguoiChan} chặn IP {Ip}", nguoiChan, ip);
        return (true, $"Đã chặn IP {ip}");
    }

    public async Task<(bool ThanhCong, string ThongBao)> GoChanIpAsync(int id)
    {
        var dong = await _context.IpBiChans.FindAsync(id);
        if (dong == null)
        {
            return (false, "IP này không còn trong danh sách chặn");
        }
        _context.IpBiChans.Remove(dong);
        await _context.SaveChangesAsync();
        await _danhSachChan.LamMoiAsync();

        _logger.LogInformation("Đã gỡ chặn IP {Ip}", dong.IpAddress);
        return (true, $"Đã gỡ chặn IP {dong.IpAddress}");
    }

    private async Task<HashSet<string>> IpDangBiChanAsync(DateTime bayGio) =>
        (await _context.IpBiChans
            .Where(x => x.HetHanLuc == null || x.HetHanLuc > bayGio)
            .Select(x => x.IpAddress)
            .ToListAsync())
        .ToHashSet();

    private static string CatBot(string giaTri, int toiDa) =>
        giaTri.Length <= toiDa ? giaTri : giaTri[..toiDa];
}
