using ExamOnlineSystem.Business.Service.IService;

namespace ExamOnlineSystem.Services;

// Vài giây một lần chuyển cảnh báo IP từ bộ nhớ xuống database, để request không phải chờ ghi
public class LuuCanhBaoIpService : BackgroundService
{
    private static readonly TimeSpan ChuKy = TimeSpan.FromSeconds(5);

    private readonly IServiceScopeFactory _scopeFactory;

    public LuuCanhBaoIpService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var dongHo = new PeriodicTimer(ChuKy);
        while (await dongHo.WaitForNextTickAsync(stoppingToken))
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IBaoMatService>().LuuCanhBaoAsync();
        }
    }
}
