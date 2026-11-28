using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

public class DanhMucThiService : IDanhMucThiService
{
    private readonly ApplicationDbContext _context;

    public DanhMucThiService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<PhongChonVM>> GetPhongAsync() =>
        await _context.PhongThis
            .OrderBy(p => p.MaPhong)
            .Select(p => new PhongChonVM
            {
                Id = p.Id,
                MaPhong = p.MaPhong,
                TenPhong = p.TenPhong,
                DiaDiem = p.DiaDiem,
                SucChua = p.SucChua,
                DangSuDung = p.DangSuDung
            })
            .ToListAsync();

    public async Task<Dictionary<int, int>> DemLichTheoPhongAsync() =>
        await _context.PhongLichThis
            .GroupBy(x => x.PhongThiId)
            .Select(g => new { g.Key, SoLich = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.SoLich);

    public async Task<string?> LuuPhongAsync(PhongThi phong)
    {
        phong.MaPhong = phong.MaPhong.Trim();
        phong.TenPhong = phong.TenPhong.Trim();
        phong.DiaDiem = string.IsNullOrWhiteSpace(phong.DiaDiem) ? null : phong.DiaDiem.Trim();
        if (await _context.PhongThis.AnyAsync(p => p.MaPhong == phong.MaPhong && p.Id != phong.Id))
        {
            return $"Mã phòng \"{phong.MaPhong}\" đã tồn tại";
        }
        if (phong.Id == 0)
        {
            _context.PhongThis.Add(phong);
        }
        else if (await _context.PhongThis.AnyAsync(p => p.Id == phong.Id))
        {
            _context.PhongThis.Update(phong);
        }
        else
        {
            return "Không tìm thấy phòng thi";
        }
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<(bool Success, string Message)> XoaPhongAsync(int id)
    {
        var phong = await _context.PhongThis.FindAsync(id);
        if (phong == null)
        {
            return (false, "Không tìm thấy phòng thi");
        }
        var soLich = await _context.PhongLichThis.CountAsync(x => x.PhongThiId == id);
        if (soLich > 0)
        {
            return (false, $"Phòng {phong.MaPhong} đang gắn với {soLich} lịch thi. Hãy bỏ \"Đang sử dụng\" thay vì xóa");
        }
        _context.PhongThis.Remove(phong);
        await _context.SaveChangesAsync();
        return (true, $"Đã xóa phòng {phong.MaPhong}");
    }

    public async Task<List<CaThi>> GetCaThiAsync() =>
        await _context.CaThis.OrderBy(c => c.GioBatDau).ThenBy(c => c.TenCa).AsNoTracking().ToListAsync();

    public async Task<string?> LuuCaThiAsync(CaThi ca)
    {
        ca.TenCa = ca.TenCa.Trim();
        if (ca.GioKetThuc <= ca.GioBatDau)
        {
            return "Giờ kết thúc phải sau giờ bắt đầu";
        }
        if (await _context.CaThis.AnyAsync(c => c.TenCa == ca.TenCa && c.Id != ca.Id))
        {
            return $"Tên ca \"{ca.TenCa}\" đã tồn tại";
        }
        if (ca.Id == 0)
        {
            _context.CaThis.Add(ca);
        }
        else if (await _context.CaThis.AnyAsync(c => c.Id == ca.Id))
        {
            _context.CaThis.Update(ca);
        }
        else
        {
            return "Không tìm thấy ca thi";
        }
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<(bool Success, string Message)> XoaCaThiAsync(int id)
    {
        var ca = await _context.CaThis.FindAsync(id);
        if (ca == null)
        {
            return (false, "Không tìm thấy ca thi");
        }
        // Lịch thi đã xếp giữ nguyên giờ, chỉ mất nhãn ca
        _context.CaThis.Remove(ca);
        await _context.SaveChangesAsync();
        return (true, $"Đã xóa {ca.TenCa}");
    }
}
