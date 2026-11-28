using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Phần thống kê người dùng online của ThongKeService
public partial class ThongKeService
{
    public async Task<ThongKeOnlineVM> GetThongKeOnlineAsync()
    {
        var phien = _online.LayDanhSach();
        var thanhVien = phien.Where(p => p.UserId != null).ToList();
        var ids = thanhVien.Select(p => p.UserId!).ToList();
        var taiKhoan = await _context.Users
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.HoTen, u.Email })
            .ToDictionaryAsync(u => u.Id);

        // Tài khoản đã bị xóa thì không còn trong bảng nên không tính
        var nguoiDungs = thanhVien
            .Where(p => taiKhoan.ContainsKey(p.UserId!))
            .OrderByDescending(p => p.HoatDongCuoi)
            .Select(p => new NguoiOnlineVM
            {
                HoTen = taiKhoan[p.UserId!].HoTen,
                Email = taiKhoan[p.UserId!].Email ?? "",
                VaiTro = p.VaiTro,
                Ip = p.Ip,
                Trang = p.Trang,
                BatDau = p.BatDau,
                HoatDongCuoi = p.HoatDongCuoi
            })
            .ToList();

        return new ThongKeOnlineVM
        {
            CapNhatLuc = DateTime.UtcNow,
            SoPhutOnline = (int)NguoiDungOnlineTracker.KhoangOnline.TotalMinutes,
            SoQuanTri = nguoiDungs.Count(n => n.VaiTro == SD.Role_Admin),
            SoGiangVien = nguoiDungs.Count(n => n.VaiTro == SD.Role_Teacher),
            SoSinhVien = nguoiDungs.Count(n => n.VaiTro == SD.Role_Student),
            SoChuaPhanQuyen = nguoiDungs.Count(n => n.VaiTro == null),
            SoKhach = phien.Count(p => p.UserId == null),
            NguoiDungs = nguoiDungs
        };
    }
}
