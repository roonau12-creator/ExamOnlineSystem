using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

public class KyThiService : IKyThiService
{
    private readonly ApplicationDbContext _context;

    public KyThiService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<KyThiListItemVM>> GetAllAsync()
    {
        var ds = await _context.KyThis
            .OrderByDescending(k => k.NgayTao)
            .Select(k => new KyThiListItemVM
            {
                Id = k.Id,
                TenKyThi = k.TenKyThi,
                TenMonHoc = k.MonHoc!.TenMonHoc,
                NguoiTao = k.NguoiTao == null ? "" : k.NguoiTao.HoTen,
                SoCaThi = _context.LichThis.Count(l => l.KyThiId == k.Id),
                CaDauTien = _context.LichThis.Where(l => l.KyThiId == k.Id).Min(l => (DateTime?)l.ThoiGianBatDau),
                CaCuoiCung = _context.LichThis.Where(l => l.KyThiId == k.Id).Max(l => (DateTime?)l.ThoiGianKetThuc)
            })
            .AsNoTracking()
            .ToListAsync();

        foreach (var k in ds)
        {
            if (k.CaDauTien.HasValue) k.CaDauTien = DateTime.SpecifyKind(k.CaDauTien.Value, DateTimeKind.Utc);
            if (k.CaCuoiCung.HasValue) k.CaCuoiCung = DateTime.SpecifyKind(k.CaCuoiCung.Value, DateTimeKind.Utc);
        }
        return ds;
    }

    public async Task<KyThi?> GetByIdAsync(int id) =>
        await _context.KyThis
            .Include(k => k.MonHoc)
            .Include(k => k.NguoiTao)
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id);

    public async Task<int> DemCaThiAsync(int kyThiId) =>
        await _context.LichThis.CountAsync(l => l.KyThiId == kyThiId);

    public async Task CreateAsync(KyThi kyThi)
    {
        _context.KyThis.Add(kyThi);
        await _context.SaveChangesAsync();
    }

    public async Task<(int SoCaCapNhat, int SoCaGiuNguyen)> UpdateAsync(KyThi kyThi)
    {
        var cu = await _context.KyThis.FirstOrDefaultAsync(k => k.Id == kyThi.Id)
                 ?? throw new KeyNotFoundException("Không tìm thấy kỳ thi");
        cu.TenKyThi = kyThi.TenKyThi;
        cu.MonHocId = kyThi.MonHocId;
        cu.MoTa = kyThi.MoTa;
        cu.ChepQuyTacTu(kyThi);

        // Ca đang hoặc đã diễn ra giữ nguyên quy tắc lúc thi
        var bayGio = DateTime.UtcNow;
        var cacCa = await _context.LichThis.Where(l => l.KyThiId == cu.Id).ToListAsync();
        var chuaThi = cacCa.Where(l => DateTime.SpecifyKind(l.ThoiGianBatDau, DateTimeKind.Utc) > bayGio).ToList();
        foreach (var ca in chuaThi)
        {
            ca.ChepQuyTacTu(kyThi);
        }

        await _context.SaveChangesAsync();
        return (chuaThi.Count, cacCa.Count - chuaThi.Count);
    }

    public async Task<(bool Success, string Message)> DeleteAsync(int id)
    {
        var kyThi = await _context.KyThis.FirstOrDefaultAsync(k => k.Id == id);
        if (kyThi == null)
        {
            return (false, "Không tìm thấy kỳ thi");
        }
        var soCa = await DemCaThiAsync(id);
        if (soCa > 0)
        {
            return (false, $"Kỳ thi \"{kyThi.TenKyThi}\" còn {soCa} ca thi. Hãy xóa các ca thi trước.");
        }

        _context.KyThis.Remove(kyThi);
        await _context.SaveChangesAsync();
        return (true, $"Đã xóa kỳ thi \"{kyThi.TenKyThi}\"");
    }
}
