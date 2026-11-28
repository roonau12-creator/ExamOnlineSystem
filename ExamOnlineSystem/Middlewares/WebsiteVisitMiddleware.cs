using ExamOnlineSystem.Data;
using ExamOnlineSystem.Models;

namespace ExamOnlineSystem.Middlewares;

// Ghi một dòng WebsiteVisits cho mỗi lượt mở trang. Không tính file tĩnh (CSS, JS, ảnh), gọi AJAX / fetch,
// gửi form, chuyển hướng, trang lỗi và trang tải trước.
public class WebsiteVisitMiddleware
{
    private const int DoDaiUrlToiDa = 2048;
    private const int DoDaiUserAgentToiDa = 512;

    private readonly RequestDelegate _next;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WebsiteVisitMiddleware> _logger;

    public WebsiteVisitMiddleware(RequestDelegate next, IServiceScopeFactory scopeFactory,
        ILogger<WebsiteVisitMiddleware> logger)
    {
        _next = next;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var thoiDiem = DateTime.UtcNow;

        await _next(context);

        if (!LaLuotMoTrang(context))
        {
            return;
        }

        try
        {
            var request = context.Request;
            var ip = context.Connection.RemoteIpAddress;
            if (ip is { IsIPv4MappedToIPv6: true })
            {
                ip = ip.MapToIPv4();
            }

            // DbContext riêng: không lưu lẫn các thay đổi còn dang dở của request
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.WebsiteVisits.Add(new WebsiteVisits
            {
                IpAddress = ip?.ToString() ?? "",
                // Không lưu query string vì có thể chứa mã bí mật
                Url = CatBot(request.PathBase.Add(request.Path).ToString(), DoDaiUrlToiDa),
                UserAgent = CatBot(request.Headers.UserAgent.ToString(), DoDaiUserAgentToiDa),
                VisitedAt = thoiDiem
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Lỗi ghi thống kê không được làm hỏng trang người dùng đang xem
            _logger.LogWarning(ex, "Không ghi được lượt truy cập {Path}", context.Request.Path);
        }
    }

    private static bool LaLuotMoTrang(HttpContext context)
    {
        var request = context.Request;
        var response = context.Response;

        if (!HttpMethods.IsGet(request.Method) || response.StatusCode != StatusCodes.Status200OK)
        {
            return false;
        }
        if (response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) != true)
        {
            return false;
        }
        // Trình duyệt mở trang luôn xin text/html; AJAX / fetch mặc định thì không
        if (!request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase)
            || request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            return false;
        }
        // Bỏ qua iframe và fetch (trình duyệt cũ không gửi header này thì vẫn tính)
        var dich = request.Headers["Sec-Fetch-Dest"].ToString();
        if (dich.Length > 0 && dich != "document")
        {
            return false;
        }
        return !request.Headers["Sec-Purpose"].ToString().Contains("prefetch", StringComparison.OrdinalIgnoreCase);
    }

    private static string CatBot(string giaTri, int toiDa) =>
        giaTri.Length <= toiDa ? giaTri : giaTri[..toiDa];
}
