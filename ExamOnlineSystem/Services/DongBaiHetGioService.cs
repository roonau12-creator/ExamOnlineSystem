using ExamOnlineSystem.Business.Service.IService;

namespace ExamOnlineSystem.Services;

// Tự nộp bài đã hết giờ, kể cả khi thí sinh đã đóng trình duyệt hoặc mất mạng:
// trang làm bài chỉ tự nộp được khi còn mở và còn kết nối.
public class DongBaiHetGioService : BackgroundService
{
    private static readonly TimeSpan ChuKy = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DongBaiHetGioService> _logger;

    public DongBaiHetGioService(IServiceScopeFactory scopeFactory, ILogger<DongBaiHetGioService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var dongHo = new PeriodicTimer(ChuKy);
        // Chạy ngay khi khởi động để nộp những bài hết giờ trong lúc máy chủ tắt
        do
        {
            // Lỗi (vd mất kết nối database) không được làm dừng ứng dụng; lượt sau thử lại
            try
            {
                List<int> hetGio;
                await using (var scope = _scopeFactory.CreateAsyncScope())
                {
                    hetGio = await scope.ServiceProvider.GetRequiredService<ILamBaiService>().GetBaiHetGioAsync();
                }
                foreach (var lanThiId in hetGio)
                {
                    // Mỗi bài một scope: một bài lỗi không chặn các bài còn lại
                    try
                    {
                        await using var scope = _scopeFactory.CreateAsyncScope();
                        await scope.ServiceProvider.GetRequiredService<ILamBaiService>().DongBaiHetGioAsync(lanThiId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Không tự nộp được lượt thi {LanThiId}", lanThiId);
                    }
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Không kiểm tra được các lượt thi hết giờ");
            }
        } while (await dongHo.WaitForNextTickAsync(stoppingToken));
    }
}
