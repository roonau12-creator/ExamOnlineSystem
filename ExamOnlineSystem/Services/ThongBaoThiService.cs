using ExamOnlineSystem.Business.Service.IService;

namespace ExamOnlineSystem.Services;

// Định kỳ sinh thông báo cho sinh viên từ dữ liệu thi (lịch mới, nhắc lịch, lịch hủy, kết quả, phúc khảo).
// Không cần sửa các chức năng quản trị: mỗi sự kiện có khóa riêng nên chạy lại không gửi trùng.
public class ThongBaoThiService : BackgroundService
{
    private static readonly TimeSpan ChuKy = TimeSpan.FromMinutes(2);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ThongBaoThiService> _logger;

    public ThongBaoThiService(IServiceScopeFactory scopeFactory, ILogger<ThongBaoThiService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var dongHo = new PeriodicTimer(ChuKy);
        do
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var soMoi = await scope.ServiceProvider.GetRequiredService<IThongBaoService>()
                    .DongBoThongBaoThiAsync(DateTime.UtcNow);
                if (soMoi > 0)
                {
                    _logger.LogInformation("Đã tạo {SoMoi} thông báo thi mới", soMoi);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Không sinh được thông báo thi");
            }
        } while (await dongHo.WaitForNextTickAsync(stoppingToken));
    }
}
