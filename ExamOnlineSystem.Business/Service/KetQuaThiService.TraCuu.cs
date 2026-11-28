using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Tra cứu kết quả nhiều lịch thi, đếm câu đúng / sai và bài đã làm của sinh viên
public partial class KetQuaThiService
{
    private const int SoIdMoiLuot = 1000; // giới hạn tham số của một câu truy vấn

    public async Task<(List<DongKetQuaVM> Dong, int TongSo)> TraCuuAsync(BoLocKetQua loc, HashSet<int>? chiLich,
        int? sinhVienId, bool chiDaCongBo, int? toiDa = null)
    {
        // Lịch nháp và đã hủy không có kết quả
        var q = _context.SinhVienDuThis.Where(x => x.LichThi!.TinhTrang == TinhTrangLichThi.CongBo);
        if (chiLich != null)
        {
            var ids = chiLich.ToList();
            q = q.Where(x => ids.Contains(x.LichThiId));
        }
        if (sinhVienId != null)
        {
            q = q.Where(x => x.SinhVienId == sinhVienId);
        }
        if (chiDaCongBo)
        {
            q = q.Where(x => x.LichThi!.NgayXacNhanKetQua != null);
        }
        var tuKhoa = loc.TuKhoa?.Trim();
        if (!string.IsNullOrEmpty(tuKhoa))
        {
            q = q.Where(x => x.SinhVien!.MaSinhVien.Contains(tuKhoa) || x.SinhVien.HoTen.Contains(tuKhoa));
        }
        if (loc.LopId != null)
        {
            q = q.Where(x => x.SinhVien!.LopId == loc.LopId);
        }
        if (loc.MonHocId != null)
        {
            q = q.Where(x => x.LichThi!.DeThi!.MonHocId == loc.MonHocId);
        }
        if (loc.LichThiId != null)
        {
            q = q.Where(x => x.LichThiId == loc.LichThiId);
        }
        // Ngày nhập theo giờ địa phương, DB lưu UTC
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

        var ds = await q
            .OrderByDescending(x => x.LichThi!.ThoiGianBatDau)
            .ThenBy(x => x.LichThiId)
            .ThenBy(x => x.SinhVien!.MaSinhVien)
            .Select(x => new DongKetQuaVM
            {
                SinhVienDuThiId = x.Id,
                LichThiId = x.LichThiId,
                TenLichThi = x.LichThi!.TenLichThi,
                TenMonHoc = x.LichThi.DeThi!.MonHoc.TenMonHoc,
                NgayThi = x.LichThi.ThoiGianBatDau,
                MaSinhVien = x.SinhVien!.MaSinhVien,
                HoTen = x.SinhVien.HoTen,
                MaLop = x.SinhVien.Lop!.MaLop,
                SoBaoDanh = x.SoBaoDanh,
                TrangThai = x.TrangThai,
                DaCongBo = x.LichThi.NgayXacNhanKetQua != null,
                TongDiem = x.LichThi.TongDiemRieng ?? x.LichThi.DeThi.TongDiem,
                DiemDat = x.LichThi.DiemDat,
                Diem = x.Diem ?? _context.LanThis
                    .Where(l => l.SinhVienDuThiId == x.Id && l.Diem != null)
                    .OrderByDescending(l => l.LanThu)
                    .Select(l => l.Diem)
                    .FirstOrDefault()
            })
            .AsNoTracking()
            .ToListAsync();

        // Đạt / không đạt tính từ điểm đã quy đổi nên lọc sau khi đọc
        ds = loc.KetQua switch
        {
            BoLocKetQua.Dat => ds.Where(d => d.DiemHe10 >= d.DiemDat).ToList(),
            BoLocKetQua.KhongDat => ds.Where(d => d.DiemHe10 < d.DiemDat).ToList(),
            BoLocKetQua.ChuaCoDiem => ds.Where(d => d.Diem == null).ToList(),
            _ => ds
        };
        var tongSo = ds.Count;
        if (toiDa != null)
        {
            ds = ds.Take(toiDa.Value).ToList();
        }
        await BoSungLuotThiAsync(ds);
        return (ds, tongSo);
    }

    // Số lượt, thời gian làm và số câu đúng / sai theo lượt được lấy kết quả (điểm cao nhất)
    private async Task BoSungLuotThiAsync(List<DongKetQuaVM> ds)
    {
        var luots = new List<LanThi>();
        foreach (var nhom in ds.Select(d => d.SinhVienDuThiId).Chunk(SoIdMoiLuot))
        {
            luots.AddRange(await _context.LanThis.Where(l => nhom.Contains(l.SinhVienDuThiId)).AsNoTracking().ToListAsync());
        }
        var theoDuThi = luots.ToLookup(l => l.SinhVienDuThiId);
        foreach (var d in ds)
        {
            d.NgayThi = DateTime.SpecifyKind(d.NgayThi, DateTimeKind.Utc);
            d.SoLuot = theoDuThi[d.SinhVienDuThiId].Count();
            var chinh = theoDuThi[d.SinhVienDuThiId]
                .Where(l => l.TrangThai != 0)
                .OrderByDescending(l => l.Diem)
                .ThenByDescending(l => l.LanThu)
                .FirstOrDefault();
            d.LanThiId = chinh?.Id;
            d.ThoiGianLam = chinh?.ThoiGianNopBai - chinh?.ThoiGianBatDau;
        }
        var thongKe = await GetThongKeCauAsync(ds.Where(d => d.LanThiId != null).Select(d => d.LanThiId!.Value));
        foreach (var d in ds.Where(d => d.LanThiId != null))
        {
            d.ThongKe = thongKe.GetValueOrDefault(d.LanThiId!.Value);
        }
    }

    public async Task<Dictionary<int, ThongKeCauVM>> GetThongKeCauAsync(IEnumerable<int> lanThiIds)
    {
        var ketQua = new Dictionary<int, ThongKeCauVM>();
        foreach (var nhom in lanThiIds.Distinct().Chunk(SoIdMoiLuot))
        {
            var cacCau = await _context.CauHoiLanThis
                .Where(c => nhom.Contains(c.LanThiId))
                .Select(c => new
                {
                    c.LanThiId,
                    c.LoaiCauHoi,
                    ToiDa = c.Diem,
                    Diem = _context.BaiLams.Where(b => b.CauHoiLanThiId == c.Id).Select(b => b.Diem).FirstOrDefault(),
                    CoTraLoi = c.LoaiCauHoi == LoaiCauHoiMa.TuLuan
                        ? _context.BaiLams.Any(b => b.CauHoiLanThiId == c.Id && b.NoiDungTraLoi != null && b.NoiDungTraLoi != "")
                        : _context.DapAnDaChons.Any(x => x.BaiLam!.CauHoiLanThiId == c.Id)
                })
                .ToListAsync();
            foreach (var g in cacCau.GroupBy(c => c.LanThiId))
            {
                var tk = new ThongKeCauVM();
                foreach (var c in g)
                {
                    if (!c.CoTraLoi) tk.BoTrong++;
                    else if (c.LoaiCauHoi == LoaiCauHoiMa.TuLuan) tk.TuLuan++;
                    else if (c.Diem >= c.ToiDa) tk.Dung++;
                    else if (c.Diem > 0) tk.MotPhan++;
                    else tk.Sai++;
                }
                ketQua[g.Key] = tk;
            }
        }
        return ketQua;
    }

    public async Task<BaiCuaToiVM?> GetBaiCuaSinhVienAsync(int sinhVienId, int lanThiId)
    {
        // Chỉ bài của chính mình, đã nộp, thuộc lịch thi đã xác nhận kết quả
        var diemDat = await _context.LanThis
            .Where(l => l.Id == lanThiId && l.TrangThai != 0 && l.SinhVienDuThi!.SinhVienId == sinhVienId &&
                        l.SinhVienDuThi.LichThi!.TinhTrang == TinhTrangLichThi.CongBo &&
                        l.SinhVienDuThi.LichThi.NgayXacNhanKetQua != null)
            .Select(l => (double?)l.SinhVienDuThi!.LichThi!.DiemDat)
            .FirstOrDefaultAsync();
        if (diemDat == null)
        {
            return null;
        }
        var bai = (await GetBaiThiAsync(lanThiId))!;
        var thongKe = await GetThongKeCauAsync(new[] { lanThiId });
        return new BaiCuaToiVM
        {
            LanThiId = bai.LanThiId,
            LichThiId = bai.LichThiId,
            LanThu = bai.LanThu,
            TrangThai = bai.TrangThai,
            TenLichThi = bai.TenLichThi,
            TenMonHoc = bai.TenMonHoc,
            ThoiGianBatDau = bai.ThoiGianBatDau,
            ThoiGianNopBai = bai.ThoiGianNopBai,
            Diem = bai.Diem,
            TongDiem = bai.TongDiem,
            DiemDat = diemDat.Value,
            ThongKe = thongKe.GetValueOrDefault(lanThiId) ?? new ThongKeCauVM(),
            CauHois = bai.CauHois.Select(c => new CauCuaToiVM
            {
                CauHoiLanThiId = c.CauHoiLanThiId,
                ThuTu = c.ThuTu,
                NoiDung = c.NoiDung,
                LoaiCauHoi = c.LoaiCauHoi,
                DiemToiDa = c.DiemToiDa,
                Diem = c.DiemDatDuoc,
                KetQua = c.KetQua,
                CoHinhAnh = c.CoHinhAnh,
                NoiDungTraLoi = c.NoiDungTraLoi,
                NhanXet = c.NhanXet,
                LuaChon = c.DapAns.Select(d => (d.NoiDung, d.DaChon)).ToList()
            }).ToList()
        };
    }
}
