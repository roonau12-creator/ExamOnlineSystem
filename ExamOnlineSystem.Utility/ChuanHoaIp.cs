using System.Net;
using System.Net.Sockets;

namespace ExamOnlineSystem.Utility;

// Một cách viết duy nhất cho mỗi địa chỉ IP, để IP ghi nhận và IP bị chặn so sánh được với nhau
public static class ChuanHoaIp
{
    // Chuỗi rỗng khi máy chủ không xác định được IP
    public static string Chuoi(IPAddress? ip)
    {
        if (ip is { IsIPv4MappedToIPv6: true })
        {
            ip = ip.MapToIPv4();
        }
        return ip?.ToString() ?? "";
    }

    // Đọc địa chỉ người dùng gõ vào. IPv4 phải đủ 4 phần (IPAddress.TryParse coi "10" là 0.0.0.10)
    public static bool TryDoc(string? giaTri, out string diaChi)
    {
        diaChi = "";
        var chuoi = giaTri?.Trim() ?? "";
        if (!IPAddress.TryParse(chuoi, out var ip)
            || (ip.AddressFamily == AddressFamily.InterNetwork && chuoi.Count(c => c == '.') != 3))
        {
            return false;
        }
        diaChi = Chuoi(ip);
        return true;
    }

    // Địa chỉ của chính máy chủ (127.0.0.1, ::1)
    public static bool LaMayChu(string diaChi) =>
        IPAddress.TryParse(diaChi, out var ip) && IPAddress.IsLoopback(ip);
}
