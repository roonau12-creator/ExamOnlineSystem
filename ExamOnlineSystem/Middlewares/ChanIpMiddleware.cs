using ExamOnlineSystem.Business.Service;
using ExamOnlineSystem.Utility;

namespace ExamOnlineSystem.Middlewares;

// Trả 403 cho mọi request từ IP bị chặn. IP của chính máy chủ không bao giờ bị chặn,
// để quản trị viên luôn còn đường vào gỡ chặn.
public class ChanIpMiddleware
{
    private const string TrangBiChan =
        """
        <!DOCTYPE html>
        <html lang="vi">
        <head><meta charset="utf-8"><title>Truy cập bị chặn</title></head>
        <body style="font-family:sans-serif;text-align:center;padding:4rem 1rem">
        <h1>Truy cập bị chặn</h1>
        <p>Địa chỉ IP của bạn đang bị chặn truy cập website này. Vui lòng liên hệ quản trị viên.</p>
        </body>
        </html>
        """;

    private readonly RequestDelegate _next;
    private readonly DanhSachChanIp _danhSach;

    public ChanIpMiddleware(RequestDelegate next, DanhSachChanIp danhSach)
    {
        _next = next;
        _danhSach = danhSach;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var ip = ChuanHoaIp.Chuoi(context.Connection.RemoteIpAddress);
        if (ip.Length > 0 && !ChuanHoaIp.LaMayChu(ip) && await _danhSach.BiChanAsync(ip))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.WriteAsync(TrangBiChan);
            return;
        }
        await _next(context);
    }
}
