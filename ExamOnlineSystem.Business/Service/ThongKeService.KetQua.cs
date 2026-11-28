using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Thống kê kết quả thi theo khoa, môn học, kỳ thi (quy ước đếm xem ThongKeKetQuaVM.cs)
public partial class ThongKeService
{
    private const string TenKhongThuocKyThi = "Lịch thi không thuộc kỳ thi nào";

    public async Task<ThongKeKetQuaVM> GetThongKeKetQuaAsync(BoLocThongKeKetQua loc)
    {
        var q = _context.SinhVienDuThis.Where(x => x.LichThi!.TinhTrang == TinhTrangLichThi.CongBo);
        if (loc.KhoaId != null)
        {
            q = q.Where(x => x.SinhVien!.KhoaId == loc.KhoaId);
        }
        if (loc.MonHocId != null)
        {
            q = q.Where(x => x.LichThi!.DeThi!.MonHocId == loc.MonHocId);
        }
        if (loc.KyThiId == BoLocThongKeKetQua.KhongThuocKyThi)
        {
            q = q.Where(x => x.LichThi!.KyThiId == null);
        }
        else if (loc.KyThiId != null)
        {
            q = q.Where(x => x.LichThi!.KyThiId == loc.KyThiId);
        }
        if (loc.TuNgay != null)
        {
            var tu = DateTime.SpecifyKind(loc.TuNgay.Value.Date, DateTimeKind.Local).ToUniversalTime();
            q = q.Where(x => x.LichThi!.ThoiGianBatDau >= tu);
        }
        if (loc.DenNgay != null && loc.DenNgay.Value.Date < DateTime.MaxValue.Date)
        {
            var den = DateTime.SpecifyKind(loc.DenNgay.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();
            q = q.Where(x => x.LichThi!.ThoiGianBatDau < den);
        }

        var dong = await q
            .Select(x => new DongThongKe
            {
                SinhVienId = x.SinhVienId,
                KhoaId = x.SinhVien!.KhoaId,
                MonHocId = x.LichThi!.DeThi!.MonHocId,
                KyThiId = x.LichThi.KyThiId,
                LichThiId = x.LichThiId,
                DaXacNhan = x.LichThi.NgayXacNhanKetQua != null,
                TongDiem = x.LichThi.TongDiemRieng ?? x.LichThi.DeThi.TongDiem,
                DiemDat = x.LichThi.DiemDat,
                Diem = x.Diem ?? _context.LanThis
                    .Where(l => l.SinhVienDuThiId == x.Id && l.Diem != null)
                    .OrderByDescending(l => l.LanThu)
                    .Select(l => l.Diem)
                    .FirstOrDefault(),
                SoLuot = _context.LanThis.Count(l => l.SinhVienDuThiId == x.Id)
            })
            .AsNoTracking()
            .ToListAsync();

        var khoas = await _context.Khoas.OrderBy(k => k.SoThuTu).ThenBy(k => k.TenKhoa)
            .Select(k => new MucChonVM(k.Id, k.TenKhoa)).ToListAsync();
        var monHocs = await _context.MonHocs.OrderBy(m => m.TenMonHoc)
            .Select(m => new MucChonVM(m.Id, m.TenMonHoc)).ToListAsync();
        var kyThis = await _context.KyThis.OrderByDescending(k => k.Id)
            .Select(k => new { k.Id, k.TenKyThi, k.MonHocId }).ToListAsync();

        // Kỳ thi trong phạm vi: lọc theo khoa hoặc ngày thì chỉ tính kỳ có dữ liệu khớp,
        // ngược lại tính cả kỳ chưa có ca thi nào
        var coDuLieu = dong.Where(d => d.KyThiId != null).Select(d => d.KyThiId!.Value).ToHashSet();
        var chiKyCoDuLieu = loc.KhoaId != null || loc.TuNgay != null || loc.DenNgay != null;
        var kyThiTinh = kyThis
            .Where(k => (loc.KyThiId == null || k.Id == loc.KyThiId) &&
                        (loc.MonHocId == null || k.MonHocId == loc.MonHocId) &&
                        (!chiKyCoDuLieu || coDuLieu.Contains(k.Id)))
            .ToList();

        var theoKhoa = dong.ToLookup(d => d.KhoaId);
        var theoMon = dong.ToLookup(d => d.MonHocId);
        var theoKy = dong.ToLookup(d => d.KyThiId);

        var vm = new ThongKeKetQuaVM
        {
            Loc = loc,
            Tong = TinhSoLieu(new SoLieuKetQuaVM(), dong, loc),
            SoKyThi = kyThiTinh.Count,
            SoCaChuaXacNhan = loc.TinhMoiDiem
                ? 0
                : dong.Where(d => !d.DaXacNhan && d.Diem != null).Select(d => d.LichThiId).Distinct().Count(),
            TheoKhoa = khoas.Where(k => theoKhoa.Contains(k.Id))
                .Select(k => TinhSoLieu(new NhomKetQuaVM { Ten = k.Ten }, theoKhoa[k.Id], loc))
                .ToList(),
            TheoMon = monHocs.Where(m => theoMon.Contains(m.Id))
                .Select(m => TinhSoLieu(new NhomKetQuaVM { Ten = m.Ten }, theoMon[m.Id], loc))
                .ToList(),
            TheoKyThi = kyThiTinh
                .Select(k => TinhSoLieu(new NhomKetQuaVM { Ten = k.TenKyThi }, theoKy[k.Id], loc))
                .ToList(),
            Khoas = khoas,
            MonHocs = monHocs,
            KyThis = kyThis.Select(k => new MucChonVM(k.Id, k.TenKyThi)).ToList()
        };
        if (theoKy.Contains(null))
        {
            vm.TheoKyThi.Add(TinhSoLieu(new NhomKetQuaVM { Ten = TenKhongThuocKyThi }, theoKy[null], loc));
        }
        return vm;
    }

    private static T TinhSoLieu<T>(T dich, IEnumerable<DongThongKe> nguon, BoLocThongKeKetQua loc)
        where T : SoLieuKetQuaVM
    {
        var ds = nguon.ToList();
        dich.SoThiSinh = ds.Select(d => d.SinhVienId).Distinct().Count();
        dich.SoThiSinhDaThi = ds.Where(d => d.SoLuot > 0).Select(d => d.SinhVienId).Distinct().Count();
        dich.SoLuotThi = ds.Sum(d => d.SoLuot);
        dich.SoCaThi = ds.Select(d => d.LichThiId).Distinct().Count();

        var coDiem = ds.Where(d => d.Diem != null && (loc.TinhMoiDiem || d.DaXacNhan)).ToList();
        dich.SoBaiCoDiem = coDiem.Count;
        dich.SoDat = coDiem.Count(d => QuyDoiDiem.Dat(d.Diem, d.TongDiem, d.DiemDat));
        dich.DiemTrungBinh = coDiem.Count == 0
            ? null
            : Math.Round(coDiem.Average(d => QuyDoiDiem.He10(d.Diem, d.TongDiem)!.Value), 2);
        return dich;
    }

    private class DongThongKe
    {
        public int SinhVienId { get; set; }
        public int KhoaId { get; set; }
        public int MonHocId { get; set; }
        public int? KyThiId { get; set; }
        public int LichThiId { get; set; }
        public bool DaXacNhan { get; set; }
        public double TongDiem { get; set; }
        public double DiemDat { get; set; }
        public double? Diem { get; set; }
        public int SoLuot { get; set; }
    }
}
