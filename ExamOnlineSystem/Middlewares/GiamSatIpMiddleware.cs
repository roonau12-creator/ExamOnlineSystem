using ExamOnlineSystem.Business.Service;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace ExamOnlineSystem.Middlewares;

// Đếm request của từng IP để cảnh báo: mọi lời gọi action (mở trang, AJAX, gửi form) và mọi request bị lỗi.
// File tĩnh tải thành công không tính, vì một lần mở trang đã kéo theo hàng chục file.
public class GiamSatIpMiddleware
{
    private readonly RequestDelegate _next;
    private readonly GiamSatIpTracker _tracker;

    public GiamSatIpMiddleware(RequestDelegate next, GiamSatIpTracker tracker)
    {
        _next = next;
        _tracker = tracker;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        finally
        {
            // Đếm sau khi xử lý xong để biết mã trạng thái
            var ip = ChuanHoaIp.Chuoi(context.Connection.RemoteIpAddress);
            var trangThai = context.Response.StatusCode;
            var laAction = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() != null;
            var tuDong = trangThai < StatusCodes.Status400BadRequest &&
                         context.GetEndpoint()?.Metadata.GetMetadata<KhongDemRequestAttribute>() != null;
            if (!tuDong && (laAction || trangThai >= StatusCodes.Status400BadRequest))
            {
                _tracker.GhiNhan(ip, LoaiCanhBaoIp.QuaNhieuRequest);
            }
            if (trangThai == StatusCodes.Status404NotFound)
            {
                _tracker.GhiNhan(ip, LoaiCanhBaoIp.QuetDuongDan);
            }
        }
    }
}
