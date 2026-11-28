using System.Globalization;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Phần thống kê lượt truy cập website của ThongKeService
public partial class ThongKeService
{
    private const int SoNgayHienThi = 30;
    private const int SoTuanHienThi = 12;
    private const int SoThangHienThi = 12;
    private const int SoNamHienThi = 5;
    private const int SoTrangHienThi = 10;
    private const int SoNgayLocMacDinh = 7;
    private const int SoLuotMoiTrang = 50;
    private static readonly DateTime NgayLocSomNhat = new(2000, 1, 1);

    public async Task<ThongKeTruyCapVM> GetThongKeTruyCapAsync(KieuThongKeTruyCap kieu)
    {
        var bayGio = DateTime.UtcNow;
        var homNay = bayGio.ToLocalTime().Date;
        var ngayMai = homNay.AddDays(1);

        var vm = new ThongKeTruyCapVM
        {
            Kieu = kieu,
            CapNhatLuc = bayGio,
            HomNay = await DemTruyCapAsync(homNay, ngayMai),
            TuanNay = await DemTruyCapAsync(DauKy(homNay, KieuThongKeTruyCap.Tuan), ngayMai),
            ThangNay = await DemTruyCapAsync(DauKy(homNay, KieuThongKeTruyCap.Thang), ngayMai),
            NamNay = await DemTruyCapAsync(DauKy(homNay, KieuThongKeTruyCap.Nam), ngayMai),
            TongLuotTruyCap = await _context.WebsiteVisits.CountAsync(),
            GhiNhanTuLuc = await _context.WebsiteVisits
                .OrderBy(v => v.VisitedAt)
                .Select(v => (DateTime?)v.VisitedAt)
                .FirstOrDefaultAsync()
        };

        var soMoc = SoMocHienThi(kieu);
        var kyNay = DauKy(homNay, kieu);
        var cacKy = Enumerable.Range(0, soMoc)
            .Select(i => LuiKy(kyNay, kieu, soMoc - 1 - i))
            .ToList();

        // SQL gộp theo (giờ UTC, IP) để không phải tải từng lượt truy cập; đổi sang giờ địa phương
        // rồi mới chia vào kỳ (múi giờ lệch tròn giờ, như giờ Việt Nam)
        var tuUtc = cacKy[0].ToUniversalTime();
        var denUtc = ngayMai.ToUniversalTime();
        var nhom = await _context.WebsiteVisits
            .Where(v => v.VisitedAt >= tuUtc && v.VisitedAt < denUtc)
            .GroupBy(v => new { v.VisitedAt.Year, v.VisitedAt.Month, v.VisitedAt.Day, v.VisitedAt.Hour, v.IpAddress })
            .Select(g => new
            {
                g.Key.Year, g.Key.Month, g.Key.Day, g.Key.Hour, g.Key.IpAddress,
                SoLuot = g.Count()
            })
            .ToListAsync();

        var theoKy = nhom.ToLookup(x => DauKy(
            GioDiaPhuong(new DateTime(x.Year, x.Month, x.Day, x.Hour, 0, 0, DateTimeKind.Utc)), kieu));

        foreach (var ky in cacKy)
        {
            var moc = TaoMocTruyCap(ky, kieu);
            moc.LaHienTai = ky == kyNay;
            moc.SoLuot = theoKy[ky].Sum(x => x.SoLuot);
            moc.SoKhach = theoKy[ky].Select(x => x.IpAddress).Distinct().Count();
            vm.Mocs.Add(moc);
        }

        vm.TrongKhoang = new SoLieuTruyCapVM
        {
            SoLuot = nhom.Sum(x => x.SoLuot),
            SoKhach = nhom.Select(x => x.IpAddress).Distinct().Count()
        };

        var cacTrang = await GopTheoTrangAsync(tuUtc, denUtc);
        vm.SoTrangDuocTruyCap = cacTrang.Count;
        vm.TrangPhoBien = cacTrang
            .OrderByDescending(t => t.SoLuot)
            .ThenByDescending(t => t.SoKhach)
            .ThenBy(t => t.DuongDan, StringComparer.OrdinalIgnoreCase)
            .Take(SoTrangHienThi)
            .ToList<TrangTruyCapVM>();

        await PhanBoTheoThietBiAsync(vm, tuUtc, denUtc);

        return vm;
    }

    public async Task<ThongKeDiaChiIpVM> GetThongKeDiaChiIpAsync(KieuThongKeTruyCap kieu, DateTime? ngay,
        int nguongPhut, int nguongGio)
    {
        var bayGio = DateTime.UtcNow;
        var homNay = bayGio.ToLocalTime().Date;
        var (tuNgay, denNgay, ngayXem) = KhoangXem(kieu, ngay, homNay);
        var tuUtc = tuNgay.ToUniversalTime();
        var denUtc = denNgay.AddDays(1).ToUniversalTime();
        var ds = _context.WebsiteVisits.Where(v => v.VisitedAt >= tuUtc && v.VisitedAt < denUtc);
        nguongPhut = Math.Max(1, nguongPhut);
        nguongGio = Math.Max(1, nguongGio);

        // SQL gộp theo (IP, trang, User-Agent) để không phải tải từng lượt truy cập
        var nhom = await ds
            .GroupBy(v => new { v.IpAddress, v.Url, v.UserAgent })
            .Select(g => new
            {
                g.Key.IpAddress, g.Key.Url, g.Key.UserAgent,
                SoLuot = g.Count(),
                LanDau = g.Min(v => v.VisitedAt),
                LanCuoi = g.Max(v => v.VisitedAt)
            })
            .ToListAsync();

        // Số lượt của từng IP trong từng giờ: dùng cho bảng theo ngày và ngưỡng giờ
        var theoGio = (await ds
                .GroupBy(v => new { v.IpAddress, v.VisitedAt.Year, v.VisitedAt.Month, v.VisitedAt.Day, v.VisitedAt.Hour })
                .Select(g => new
                {
                    g.Key.IpAddress, g.Key.Year, g.Key.Month, g.Key.Day, g.Key.Hour,
                    SoLuot = g.Count()
                })
                .ToListAsync())
            .Select(x => (x.IpAddress, x.SoLuot,
                Gio: new DateTime(x.Year, x.Month, x.Day, x.Hour, 0, 0, DateTimeKind.Utc)))
            .ToList();

        // Chỉ lấy về những phút chạm ngưỡng (HAVING)
        var phutVuot = await ds
            .GroupBy(v => new
            {
                v.IpAddress, v.VisitedAt.Year, v.VisitedAt.Month, v.VisitedAt.Day, v.VisitedAt.Hour,
                v.VisitedAt.Minute
            })
            .Where(g => g.Count() >= nguongPhut)
            .Select(g => new
            {
                g.Key.IpAddress, g.Key.Year, g.Key.Month, g.Key.Day, g.Key.Hour, g.Key.Minute,
                SoLuot = g.Count()
            })
            .ToListAsync();

        var theoNgay = theoGio
            .GroupBy(x => GioDiaPhuong(x.Gio).Date)
            .Select(g =>
            {
                var cacIp = g.GroupBy(x => x.IpAddress)
                    .Select(ip => (DiaChi: ip.Key, SoLuot: ip.Sum(x => x.SoLuot)))
                    .ToList();
                var nhieuNhat = cacIp.OrderByDescending(x => x.SoLuot).ThenBy(x => x.DiaChi).First();
                return new IpTheoNgayVM
                {
                    Ngay = g.Key,
                    SoIp = cacIp.Count,
                    SoLuot = cacIp.Sum(x => x.SoLuot),
                    IpNhieuNhat = nhieuNhat.DiaChi,
                    SoLuotCuaIpNhieuNhat = nhieuNhat.SoLuot
                };
            })
            .OrderByDescending(x => x.Ngay)
            .ToList();

        var phutTheoIp = phutVuot.ToLookup(x => x.IpAddress);
        var batThuongs = theoGio
            .GroupBy(x => x.IpAddress)
            .Select(g =>
            {
                var gioCaoNhat = g.MaxBy(x => x.SoLuot);
                var cacPhut = phutTheoIp[g.Key].ToList();
                var phutCaoNhat = cacPhut.MaxBy(x => x.SoLuot);
                return new IpBatThuongVM
                {
                    DiaChi = g.Key,
                    SoLuot = g.Sum(x => x.SoLuot),
                    SoPhutVuot = cacPhut.Count,
                    SoGioVuot = g.Count(x => x.SoLuot >= nguongGio),
                    CaoNhatPhut = phutCaoNhat?.SoLuot ?? 0,
                    PhutCaoNhat = phutCaoNhat == null
                        ? null
                        : new DateTime(phutCaoNhat.Year, phutCaoNhat.Month, phutCaoNhat.Day,
                            phutCaoNhat.Hour, phutCaoNhat.Minute, 0, DateTimeKind.Utc),
                    CaoNhatGio = gioCaoNhat.SoLuot,
                    GioCaoNhat = gioCaoNhat.Gio
                };
            })
            .Where(x => x.SoPhutVuot > 0 || x.SoGioVuot > 0)
            // Xếp theo mức vượt so với ngưỡng, lấy bên cao hơn giữa phút và giờ
            .OrderByDescending(x => Math.Max(x.CaoNhatPhut / (double)nguongPhut, x.CaoNhatGio / (double)nguongGio))
            .ToList();

        return new ThongKeDiaChiIpVM
        {
            Kieu = kieu,
            Ngay = ngayXem,
            CapNhatLuc = bayGio,
            TuNgay = tuNgay,
            DenNgay = denNgay,
            TheoNgay = theoNgay,
            NguongPhut = nguongPhut,
            NguongGio = nguongGio,
            BatThuongs = batThuongs,
            DiaChis = nhom
                .GroupBy(x => x.IpAddress)
                .Select(g =>
                {
                    var cuoi = g.MaxBy(x => x.LanCuoi)!;
                    var thongTin = PhanTichUserAgent.PhanTich(cuoi.UserAgent);
                    return new DiaChiIpVM
                    {
                        DiaChi = g.Key,
                        SoLuot = g.Sum(x => x.SoLuot),
                        SoTrang = g.Select(x => ChuanHoaDuongDan(x.Url)).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                        LanDau = g.Min(x => x.LanDau),
                        LanCuoi = cuoi.LanCuoi,
                        TrangCuoi = ChuanHoaDuongDan(cuoi.Url),
                        ThietBi = thongTin.ThietBi,
                        TrinhDuyet = thongTin.TrinhDuyet,
                        HeDieuHanh = thongTin.HeDieuHanh
                    };
                })
                .OrderByDescending(d => d.LanCuoi)
                .ToList()
        };
    }

    public async Task<ThongKeTrangDaTruyCapVM> GetThongKeTrangDaTruyCapAsync(KieuThongKeTruyCap kieu,
        string? diaChiIp = null, DateTime? ngay = null)
    {
        var bayGio = DateTime.UtcNow;
        var homNay = bayGio.ToLocalTime().Date;
        var (tuNgay, denNgay, ngayXem) = KhoangXem(kieu, ngay, homNay);
        var trangs = await GopTheoTrangAsync(
            tuNgay.ToUniversalTime(), denNgay.AddDays(1).ToUniversalTime(), diaChiIp);

        return new ThongKeTrangDaTruyCapVM
        {
            Kieu = kieu,
            Ngay = ngayXem,
            DiaChiIp = diaChiIp,
            CapNhatLuc = bayGio,
            TuNgay = tuNgay,
            Trangs = trangs.OrderByDescending(t => t.LanCuoi).ToList()
        };
    }

    public async Task<ThongKeThoiGianTruyCapVM> GetThongKeThoiGianTruyCapAsync(DateTime? tuNgay,
        DateTime? denNgay, string? diaChiIp, int trang)
    {
        var bayGio = DateTime.UtcNow;
        var homNay = bayGio.ToLocalTime().Date;
        var den = GioiHanNgay(denNgay ?? homNay, homNay);
        var tu = GioiHanNgay(tuNgay ?? den.AddDays(1 - SoNgayLocMacDinh), homNay);
        if (tu > den)
        {
            (tu, den) = (den, tu);
        }

        var tuUtc = tu.ToUniversalTime();
        var denUtc = den.AddDays(1).ToUniversalTime();
        var ds = _context.WebsiteVisits.Where(v => v.VisitedAt >= tuUtc && v.VisitedAt < denUtc);
        diaChiIp = string.IsNullOrWhiteSpace(diaChiIp) ? null : diaChiIp.Trim();
        if (diaChiIp != null)
        {
            ds = ds.Where(v => v.IpAddress == diaChiIp);
        }

        var tongLuot = await ds.CountAsync();
        var tongSoTrang = Math.Max(1, (int)Math.Ceiling(tongLuot / (double)SoLuotMoiTrang));
        trang = Math.Clamp(trang, 1, tongSoTrang);

        var luots = await ds
            .OrderByDescending(v => v.VisitedAt)
            .ThenByDescending(v => v.Id)
            .Skip((trang - 1) * SoLuotMoiTrang)
            .Take(SoLuotMoiTrang)
            .ToListAsync();

        return new ThongKeThoiGianTruyCapVM
        {
            CapNhatLuc = bayGio,
            TuNgay = tu,
            DenNgay = den,
            DiaChiIp = diaChiIp,
            TongLuot = tongLuot,
            TrangHienTai = trang,
            TongSoTrang = tongSoTrang,
            SoDongMoiTrang = SoLuotMoiTrang,
            Luots = luots
                .Select(v =>
                {
                    var thongTin = PhanTichUserAgent.PhanTich(v.UserAgent);
                    return new LuotTruyCapVM
                    {
                        ThoiDiem = v.VisitedAt,
                        DiaChiIp = v.IpAddress,
                        DuongDan = ChuanHoaDuongDan(v.Url),
                        ThietBi = thongTin.ThietBi,
                        TrinhDuyet = thongTin.TrinhDuyet,
                        HeDieuHanh = thongTin.HeDieuHanh
                    };
                })
                .ToList()
        };
    }

    // Lượt truy cập theo thiết bị / trình duyệt / hệ điều hành trong khoảng [tuUtc, denUtc)
    private async Task PhanBoTheoThietBiAsync(ThongKeTruyCapVM vm, DateTime tuUtc, DateTime denUtc)
    {
        // SQL gộp theo chuỗi User-Agent, mỗi chuỗi khác nhau chỉ phân tích một lần
        var nhom = await _context.WebsiteVisits
            .Where(v => v.VisitedAt >= tuUtc && v.VisitedAt < denUtc)
            .GroupBy(v => v.UserAgent)
            .Select(g => new { UserAgent = g.Key, SoLuot = g.Count() })
            .ToListAsync();
        var ds = nhom
            .Select(x => (ThongTin: PhanTichUserAgent.PhanTich(x.UserAgent), x.SoLuot))
            .ToList();

        List<NhomTruyCapVM> Gop(Func<ThongTinTruyCap, string> chon) => ds
            .GroupBy(x => chon(x.ThongTin))
            .Select(g => new NhomTruyCapVM { Ten = g.Key, SoLuot = g.Sum(x => x.SoLuot) })
            .OrderByDescending(x => x.SoLuot)
            .ThenBy(x => x.Ten)
            .ToList();

        vm.TheoThietBi = Gop(t => t.ThietBi);
        vm.TheoTrinhDuyet = Gop(t => t.TrinhDuyet);
        vm.TheoHeDieuHanh = Gop(t => t.HeDieuHanh);
    }

    // Số lượt, số khách, lần đầu / lần cuối của từng trang trong khoảng [tuUtc, denUtc);
    // diaChiIp khác null thì chỉ tính các lượt của IP đó
    private async Task<List<TrangDaTruyCapVM>> GopTheoTrangAsync(DateTime tuUtc, DateTime denUtc,
        string? diaChiIp = null)
    {
        var ds = _context.WebsiteVisits.Where(v => v.VisitedAt >= tuUtc && v.VisitedAt < denUtc);
        if (diaChiIp != null)
        {
            ds = ds.Where(v => v.IpAddress == diaChiIp);
        }

        var nhom = await ds
            .GroupBy(v => new { v.Url, v.IpAddress })
            .Select(g => new
            {
                g.Key.Url, g.Key.IpAddress,
                SoLuot = g.Count(),
                LanDau = g.Min(v => v.VisitedAt),
                LanCuoi = g.Max(v => v.VisitedAt)
            })
            .ToListAsync();

        return nhom
            .GroupBy(x => ChuanHoaDuongDan(x.Url), StringComparer.OrdinalIgnoreCase)
            .Select(g => new TrangDaTruyCapVM
            {
                DuongDan = g.Key,
                SoLuot = g.Sum(x => x.SoLuot),
                SoKhach = g.Select(x => x.IpAddress).Distinct().Count(),
                LanDau = g.Min(x => x.LanDau),
                LanCuoi = g.Max(x => x.LanCuoi)
            })
            .ToList();
    }

    // Ngày gõ tay trên URL có thể nằm ngoài phạm vi hợp lệ nên chặn hai đầu
    private static DateTime GioiHanNgay(DateTime ngay, DateTime homNay) =>
        ngay > homNay ? homNay : ngay < NgayLocSomNhat ? NgayLocSomNhat : ngay.Date;

    // Khoảng ngày đang xem (tính cả hai đầu): đúng ngày được chọn, nếu không thì theo kiểu
    private static (DateTime Tu, DateTime Den, DateTime? Ngay) KhoangXem(KieuThongKeTruyCap kieu,
        DateTime? ngay, DateTime homNay)
    {
        if (ngay.HasValue)
        {
            var chon = GioiHanNgay(ngay.Value, homNay);
            return (chon, chon, chon);
        }
        return (LuiKy(DauKy(homNay, kieu), kieu, SoMocHienThi(kieu) - 1), homNay, null);
    }

    // Gộp các cách viết của cùng một trang theo route mặc định: bỏ "/" và "/Index" ở cuối;
    // "/Customer", "/Customer/Home", "/Home" đều là trang chủ "/"
    private static string ChuanHoaDuongDan(string url)
    {
        var duongDan = url.TrimEnd('/');
        if (duongDan.EndsWith("/Index", StringComparison.OrdinalIgnoreCase))
        {
            duongDan = duongDan[..^"/Index".Length];
        }
        var laTrangChu = duongDan.Length == 0
            || new[] { "/Customer", "/Customer/Home", "/Home" }.Contains(duongDan, StringComparer.OrdinalIgnoreCase);
        return laTrangChu ? "/" : duongDan;
    }

    // Số lượt và số khách trong khoảng [tu, den) theo giờ địa phương
    private async Task<SoLieuTruyCapVM> DemTruyCapAsync(DateTime tu, DateTime den)
    {
        var tuUtc = tu.ToUniversalTime();
        var denUtc = den.ToUniversalTime();
        var ds = _context.WebsiteVisits.Where(v => v.VisitedAt >= tuUtc && v.VisitedAt < denUtc);
        return new SoLieuTruyCapVM
        {
            SoLuot = await ds.CountAsync(),
            SoKhach = await ds.Select(v => v.IpAddress).Distinct().CountAsync()
        };
    }

    private static int SoMocHienThi(KieuThongKeTruyCap kieu) => kieu switch
    {
        KieuThongKeTruyCap.Tuan => SoTuanHienThi,
        KieuThongKeTruyCap.Thang => SoThangHienThi,
        KieuThongKeTruyCap.Nam => SoNamHienThi,
        _ => SoNgayHienThi
    };

    // Ngày đầu tiên của kỳ chứa ngày đã cho
    private static DateTime DauKy(DateTime ngay, KieuThongKeTruyCap kieu) => kieu switch
    {
        KieuThongKeTruyCap.Tuan => ngay.Date.AddDays(-(((int)ngay.DayOfWeek + 6) % 7)),
        KieuThongKeTruyCap.Thang => new DateTime(ngay.Year, ngay.Month, 1),
        KieuThongKeTruyCap.Nam => new DateTime(ngay.Year, 1, 1),
        _ => ngay.Date
    };

    private static DateTime LuiKy(DateTime dauKy, KieuThongKeTruyCap kieu, int soKy) => kieu switch
    {
        KieuThongKeTruyCap.Tuan => dauKy.AddDays(-7 * soKy),
        KieuThongKeTruyCap.Thang => dauKy.AddMonths(-soKy),
        KieuThongKeTruyCap.Nam => dauKy.AddYears(-soKy),
        _ => dauKy.AddDays(-soKy)
    };

    private static MocTruyCapVM TaoMocTruyCap(DateTime dauKy, KieuThongKeTruyCap kieu)
    {
        // Dấu "/" trong định dạng ngày phải giữ nguyên, không đổi theo culture của máy chủ
        var vanHoa = CultureInfo.InvariantCulture;
        switch (kieu)
        {
            case KieuThongKeTruyCap.Tuan:
                var tuan = ISOWeek.GetWeekOfYear(dauKy);
                var namCuaTuan = ISOWeek.GetYear(dauKy);
                return new MocTruyCapVM
                {
                    Nhan = $"T{tuan}",
                    NhanPhu = namCuaTuan.ToString(),
                    NhanDayDu = string.Create(vanHoa,
                        $"Tuần {tuan}/{namCuaTuan} ({dauKy:dd/MM} – {dauKy.AddDays(6):dd/MM/yyyy})")
                };
            case KieuThongKeTruyCap.Thang:
                return new MocTruyCapVM
                {
                    Nhan = $"Th{dauKy.Month}",
                    NhanPhu = dauKy.Year.ToString(),
                    NhanDayDu = $"Tháng {dauKy.Month}/{dauKy.Year}"
                };
            case KieuThongKeTruyCap.Nam:
                return new MocTruyCapVM
                {
                    Nhan = dauKy.Year.ToString(),
                    NhanDayDu = $"Năm {dauKy.Year}"
                };
            default:
                return new MocTruyCapVM
                {
                    Nhan = dauKy.ToString("dd", vanHoa),
                    NhanPhu = $"Th{dauKy.Month}",
                    NhanDayDu = dauKy.ToString("dd/MM/yyyy", vanHoa)
                };
        }
    }
}
