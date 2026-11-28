using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Phần thống kê sinh viên đăng nhập của ThongKeService. Cách chia kỳ dùng chung với ThongKeService.TruyCap.cs.
// Sinh viên = tài khoản có hồ sơ trong bảng SinhViens.
public partial class ThongKeService
{
    public async Task<ThongKeDangNhapVM> GetThongKeDangNhapAsync(KieuThongKeTruyCap kieu)
    {
        var bayGio = DateTime.UtcNow;
        var homNay = bayGio.ToLocalTime().Date;
        var kyNay = DauKy(homNay, kieu);
        var soMoc = SoMocHienThi(kieu);
        var cacKy = Enumerable.Range(0, soMoc)
            .Select(i => LuiKy(kyNay, kieu, soMoc - 1 - i))
            .ToList();

        // Một lần tải đủ cho cả biểu đồ lẫn 4 thẻ: khoảng bắt đầu sớm nhất giữa mốc đầu và đầu năm / đầu tuần
        var dauNam = DauKy(homNay, KieuThongKeTruyCap.Nam);
        var dauTuan = DauKy(homNay, KieuThongKeTruyCap.Tuan);
        var tu = new[] { cacKy[0], dauNam, dauTuan }.Min();
        var tuUtc = tu.ToUniversalTime();
        var denUtc = homNay.AddDays(1).ToUniversalTime();

        var lichSu = (await _context.LichSuDangNhaps
                .Where(l => l.ThoiGian >= tuUtc && l.ThoiGian < denUtc)
                .Join(_context.SinhViens, l => l.ApplicationUserId, s => s.ApplicationUserId,
                    (l, s) => new { SinhVienId = s.Id, l.ThoiGian })
                .ToListAsync())
            .Select(x => (x.SinhVienId, Ngay: GioDiaPhuong(x.ThoiGian).Date))
            .ToList();

        static SoLieuDangNhapVM Dem(IEnumerable<(int SinhVienId, DateTime Ngay)> ds)
        {
            var danhSach = ds.ToList();
            return new SoLieuDangNhapVM
            {
                SoLanDangNhap = danhSach.Count,
                SoSinhVien = danhSach.Select(x => x.SinhVienId).Distinct().Count()
            };
        }

        var trongKhoang = lichSu.Where(x => x.Ngay >= cacKy[0]).ToList();
        var theoKy = trongKhoang.ToLookup(x => DauKy(x.Ngay, kieu));

        var vm = new ThongKeDangNhapVM
        {
            Kieu = kieu,
            CapNhatLuc = bayGio,
            HomNay = Dem(lichSu.Where(x => x.Ngay == homNay)),
            TuanNay = Dem(lichSu.Where(x => x.Ngay >= dauTuan)),
            ThangNay = Dem(lichSu.Where(x => x.Ngay >= DauKy(homNay, KieuThongKeTruyCap.Thang))),
            NamNay = Dem(lichSu.Where(x => x.Ngay >= dauNam)),
            TrongKhoang = Dem(trongKhoang),
            GhiNhanTuLuc = await _context.LichSuDangNhaps
                .OrderBy(l => l.ThoiGian)
                .Select(l => (DateTime?)l.ThoiGian)
                .FirstOrDefaultAsync()
        };

        foreach (var ky in cacKy)
        {
            var nhan = TaoMocTruyCap(ky, kieu);
            var soLieu = Dem(theoKy[ky]);
            vm.Mocs.Add(new MocDangNhapVM
            {
                Nhan = nhan.Nhan,
                NhanPhu = nhan.NhanPhu,
                NhanDayDu = nhan.NhanDayDu,
                LaHienTai = ky == kyNay,
                SoLanDangNhap = soLieu.SoLanDangNhap,
                SoSinhVien = soLieu.SoSinhVien
            });
        }

        var soLanTheoSinhVien = trongKhoang.GroupBy(x => x.SinhVienId).ToDictionary(g => g.Key, g => g.Count());
        var sinhViens = await _context.SinhViens
            .Select(s => new SinhVienDangNhapVM
            {
                SinhVienId = s.Id,
                MaSinhVien = s.MaSinhVien,
                HoTen = s.HoTen,
                TenLop = s.Lop!.TenLop,
                LanDangNhapCuoi = s.ApplicationUser!.LanDangNhapCuoi
            })
            .ToListAsync();
        foreach (var s in sinhViens)
        {
            s.SoLanDangNhap = soLanTheoSinhVien.GetValueOrDefault(s.SinhVienId);
        }
        vm.SinhViens = sinhViens
            .OrderByDescending(s => s.SoLanDangNhap)
            .ThenByDescending(s => s.LanDangNhapCuoi)
            .ThenBy(s => s.MaSinhVien)
            .ToList();

        return vm;
    }
}
