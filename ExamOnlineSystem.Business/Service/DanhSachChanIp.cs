using ExamOnlineSystem.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ExamOnlineSystem.Business.Service;

// Bản sao trong bộ nhớ của bảng IpBiChans (đăng ký Singleton) để không truy vấn ở mỗi request.
// Chặn / gỡ chặn trên trang quản trị có hiệu lực ngay; sửa thẳng trong database thì sau tối đa 30 giây.
public class DanhSachChanIp
{
    private static readonly TimeSpan HanDung = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DanhSachChanIp> _logger;
    private readonly SemaphoreSlim _dangTai = new(1, 1);

    // IP -> thời điểm hết hạn (null: không hết hạn). Thay cả bộ mỗi lần tải, không sửa tại chỗ
    private volatile Dictionary<string, DateTime?> _ds = new();
    private long _taiLuc;   // Ticks UTC, 0 là chưa tải lần nào

    public DanhSachChanIp(IServiceScopeFactory scopeFactory, ILogger<DanhSachChanIp> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async ValueTask<bool> BiChanAsync(string ip)
    {
        if (DaCu())
        {
            await TaiLaiAsync(batBuoc: false);
        }
        return _ds.TryGetValue(ip, out var hetHan) && (hetHan == null || hetHan > DateTime.UtcNow);
    }

    public Task LamMoiAsync() => TaiLaiAsync(batBuoc: true);

    private bool DaCu() => DateTime.UtcNow.Ticks - Interlocked.Read(ref _taiLuc) > HanDung.Ticks;

    private async Task TaiLaiAsync(bool batBuoc)
    {
        await _dangTai.WaitAsync();
        try
        {
            // Request khác vừa tải xong trong lúc chờ
            if (!batBuoc && !DaCu())
            {
                return;
            }
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                _ds = await db.IpBiChans.AsNoTracking()
                    .ToDictionaryAsync(x => x.IpAddress, x => x.HetHanLuc);
            }
            catch (Exception ex)
            {
                // Không đọc được thì giữ danh sách cũ, không chặn cả website vì lỗi database
                _logger.LogError(ex, "Không tải được danh sách IP bị chặn");
            }
            Interlocked.Exchange(ref _taiLuc, DateTime.UtcNow.Ticks);
        }
        finally
        {
            _dangTai.Release();
        }
    }
}
