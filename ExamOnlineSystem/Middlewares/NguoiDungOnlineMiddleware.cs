using System.Security.Claims;
using ExamOnlineSystem.Business.Service;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace ExamOnlineSystem.Middlewares;

// Đánh dấu người gọi là đang online mỗi khi họ gọi tới một action (mở trang, AJAX, gửi form).
// File tĩnh và đường dẫn không tồn tại không tính.
public class NguoiDungOnlineMiddleware
{
    private const int DoDaiToiDa = 512;

    private readonly RequestDelegate _next;
    private readonly NguoiDungOnlineTracker _tracker;

    public NguoiDungOnlineMiddleware(RequestDelegate next, NguoiDungOnlineTracker tracker)
    {
        _next = next;
        _tracker = tracker;
    }

    public Task InvokeAsync(HttpContext context)
    {
        // Ghi trước khi chạy action để người đang xem trang thống kê cũng có trong danh sách
        if (context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() != null)
        {
            GhiNhan(context);
        }
        return _next(context);
    }

    private void GhiNhan(HttpContext context)
    {
        var request = context.Request;
        var user = context.User;
        var userId = user.Identity?.IsAuthenticated == true
            ? user.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;
        // Nhiều vai trò thì lấy vai trò cao nhất
        var vaiTro = userId == null ? null : VaiTroLabel.TatCa.FirstOrDefault(user.IsInRole);

        var ip = context.Connection.RemoteIpAddress;
        if (ip is { IsIPv4MappedToIPv6: true })
        {
            ip = ip.MapToIPv4();
        }

        var laMoTrang = HttpMethods.IsGet(request.Method)
                        && request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase)
                        && request.Headers.XRequestedWith != "XMLHttpRequest";

        _tracker.GhiNhan(userId, vaiTro, ip?.ToString() ?? "",
            CatBot(request.Headers.UserAgent.ToString()),
            laMoTrang ? CatBot(request.PathBase.Add(request.Path).ToString()) : null);
    }

    private static string CatBot(string giaTri) =>
        giaTri.Length <= DoDaiToiDa ? giaTri : giaTri[..DoDaiToiDa];
}
