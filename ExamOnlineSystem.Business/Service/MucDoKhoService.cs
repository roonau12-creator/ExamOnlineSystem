using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

public class MucDoKhoService : IMucDoKhoService
{
    private readonly ApplicationDbContext _context;
    private DanhSachMucDo? _danhSach; // service scoped nên chỉ nhớ trong một request

    public MucDoKhoService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DanhSachMucDo> LayDanhSachAsync() =>
        _danhSach ??= new DanhSachMucDo(await _context.MucDoKhos.AsNoTracking().ToListAsync());

    public async Task<MucDoKho?> GetByIdAsync(int id) =>
        await _context.MucDoKhos.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);

    public async Task<bool> TenDaTonTaiAsync(string ten, int? boQuaId = null)
    {
        var tenGon = ten.Trim();
        return await _context.MucDoKhos.AnyAsync(m => m.TenMucDo == tenGon && m.Id != boQuaId);
    }

    public async Task<Dictionary<int, int>> DemCauHoiAsync() =>
        await _context.CauHois
            .GroupBy(c => c.MucDo)
            .Select(g => new { MucDo = g.Key, SoCau = g.Count() })
            .ToDictionaryAsync(x => x.MucDo, x => x.SoCau);

    public async Task CreateAsync(MucDoKho mucDo)
    {
        _context.MucDoKhos.Add(mucDo);
        await _context.SaveChangesAsync();
        _danhSach = null;
    }

    public async Task<bool> UpdateAsync(MucDoKho mucDo)
    {
        var cu = await _context.MucDoKhos.FirstOrDefaultAsync(m => m.Id == mucDo.Id);
        if (cu == null)
        {
            return false;
        }

        cu.TenMucDo = mucDo.TenMucDo;
        cu.MauSac = mucDo.MauSac;
        cu.ThuTu = mucDo.ThuTu;
        cu.HeSoDiem = mucDo.HeSoDiem;
        cu.MoTa = mucDo.MoTa;
        await _context.SaveChangesAsync();
        _danhSach = null;
        return true;
    }

    public async Task<(bool Success, string Message)> DeleteAsync(int id)
    {
        var mucDo = await _context.MucDoKhos.FirstOrDefaultAsync(m => m.Id == id);
        if (mucDo == null)
        {
            return (false, "Không tìm thấy mức độ");
        }

        var soCau = await _context.CauHois.CountAsync(c => c.MucDo == id);
        if (soCau > 0)
        {
            return (false, $"Mức \"{mucDo.TenMucDo}\" đang có {soCau} câu hỏi nên không xóa được. " +
                           "Hãy chuyển các câu này sang mức khác trước.");
        }
        if (await _context.MucDoKhos.CountAsync() <= 1)
        {
            return (false, "Phải còn ít nhất một mức độ khó");
        }

        _context.MucDoKhos.Remove(mucDo);
        await _context.SaveChangesAsync();
        _danhSach = null;
        return (true, $"Đã xóa mức \"{mucDo.TenMucDo}\"");
    }
}
