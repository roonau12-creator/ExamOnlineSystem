using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Phần thống kê số lượt thi của ThongKeService. Cách chia kỳ dùng chung với ThongKeService.TruyCap.cs.
public partial class ThongKeService
{
    public async Task<ThongKeLuotThiVM> GetThongKeLuotThiAsync(KieuThongKeTruyCap kieu)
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

        var luotThi = (await _context.LanThis
                .Where(l => l.ThoiGianBatDau >= tuUtc && l.ThoiGianBatDau < denUtc)
                .Select(l => new
                {
                    l.SinhVienDuThi!.SinhVienId,
                    l.SinhVienDuThi!.LichThiId,
                    l.ThoiGianBatDau,
                    l.TrangThai
                })
                .ToListAsync())
            .Select(x => (x.SinhVienId, x.LichThiId, Ngay: GioDiaPhuong(x.ThoiGianBatDau).Date, x.TrangThai))
            .ToList();

        static T Dem<T>(IEnumerable<(int SinhVienId, int LichThiId, DateTime Ngay, int TrangThai)> ds, T dich)
            where T : SoLieuLuotThiVM
        {
            var danhSach = ds.ToList();
            dich.SoLuotThi = danhSach.Count;
            dich.SoSinhVien = danhSach.Select(x => x.SinhVienId).Distinct().Count();
            dich.SoDangLam = danhSach.Count(x => x.TrangThai == 0);
            dich.SoDaNop = danhSach.Count(x => x.TrangThai == 1);
            dich.SoHetGio = danhSach.Count(x => x.TrangThai == 2);
            dich.SoDinhChi = danhSach.Count(x => x.TrangThai == 3);
            return dich;
        }

        var trongKhoang = luotThi.Where(x => x.Ngay >= cacKy[0]).ToList();
        var theoKy = trongKhoang.ToLookup(x => DauKy(x.Ngay, kieu));

        var vm = new ThongKeLuotThiVM
        {
            Kieu = kieu,
            CapNhatLuc = bayGio,
            HomNay = Dem(luotThi.Where(x => x.Ngay == homNay), new SoLieuLuotThiVM()),
            TuanNay = Dem(luotThi.Where(x => x.Ngay >= dauTuan), new SoLieuLuotThiVM()),
            ThangNay = Dem(luotThi.Where(x => x.Ngay >= DauKy(homNay, KieuThongKeTruyCap.Thang)), new SoLieuLuotThiVM()),
            NamNay = Dem(luotThi.Where(x => x.Ngay >= dauNam), new SoLieuLuotThiVM()),
            TrongKhoang = Dem(trongKhoang, new SoLieuLuotThiVM()),
            TongLuotThi = await _context.LanThis.CountAsync(),
            GhiNhanTuLuc = await _context.LanThis
                .OrderBy(l => l.ThoiGianBatDau)
                .Select(l => (DateTime?)l.ThoiGianBatDau)
                .FirstOrDefaultAsync()
        };

        foreach (var ky in cacKy)
        {
            var nhan = TaoMocTruyCap(ky, kieu);
            vm.Mocs.Add(Dem(theoKy[ky], new MocLuotThiVM
            {
                Nhan = nhan.Nhan,
                NhanPhu = nhan.NhanPhu,
                NhanDayDu = nhan.NhanDayDu,
                LaHienTai = ky == kyNay
            }));
        }

        var theoLichThi = trongKhoang.ToLookup(x => x.LichThiId);
        var lichThiIds = theoLichThi.Select(g => g.Key).ToList();
        var lichThis = await _context.LichThis
            .Where(l => lichThiIds.Contains(l.Id))
            .Select(l => new LichThiLuotThiVM
            {
                LichThiId = l.Id,
                TenLichThi = l.TenLichThi,
                TenMonHoc = l.DeThi!.MonHoc.TenMonHoc,
                BatDauLichThi = l.ThoiGianBatDau
            })
            .ToListAsync();
        vm.LichThis = lichThis
            .Select(l => Dem(theoLichThi[l.LichThiId], l))
            .OrderByDescending(l => l.SoLuotThi)
            .ThenByDescending(l => l.BatDauLichThi)
            .ToList();

        return vm;
    }
}
