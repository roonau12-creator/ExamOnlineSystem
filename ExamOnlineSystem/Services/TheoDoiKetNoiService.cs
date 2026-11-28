using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;

namespace ExamOnlineSystem.Services;

// Ghi nhận thí sinh mất kết nối: trang làm bài ngừng gửi tín hiệu (mất mạng, tắt máy, đóng trình duyệt)
public class TheoDoiKetNoiService : BackgroundService
{
    private static readonly TimeSpan ChuKy = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TheoDoiKetNoiService> _logger;

    public TheoDoiKetNoiService(IServiceScopeFactory scopeFactory, ILogger<TheoDoiKetNoiService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Vừa khởi động thì mọi bài đều "im lặng" do máy chủ tắt: chờ trang làm bài gửi tín hiệu trở lại đã
        await Task.Delay(TimeSpan.FromSeconds(QuyTacGiamSat.MatKetNoiSauGiay), stoppingToken);
        using var dongHo = new PeriodicTimer(ChuKy);
        do
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IGiamSatService>().DanhDauMatKetNoiAsync();
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Không kiểm tra được kết nối của thí sinh");
            }
        } while (await dongHo.WaitForNextTickAsync(stoppingToken));
    }
}
