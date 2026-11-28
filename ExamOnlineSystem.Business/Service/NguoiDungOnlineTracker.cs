using System.Collections.Concurrent;

namespace ExamOnlineSystem.Business.Service;

// Một người đang online: tài khoản đã đăng nhập (UserId) hoặc khách (UserId = null). Thời gian là giờ UTC.
public record PhienOnline(string? UserId, string? VaiTro, string Ip, string Trang, DateTime BatDau, DateTime HoatDongCuoi);

// Danh sách người đang online, giữ trong bộ nhớ (đăng ký Singleton). Mất khi khởi động lại ứng dụng
// và chỉ đúng khi website chạy trên một máy chủ.
// Mỗi tài khoản tính một lần dù mở nhiều thiết bị; khách được phân biệt theo IP + trình duyệt.
public class NguoiDungOnlineTracker
{
    // Không hoạt động quá khoảng này thì coi là đã rời đi
    public static readonly TimeSpan KhoangOnline = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<string, PhienOnline> _phien = new();
    private long _lanDonCuoi = DateTime.UtcNow.Ticks;

    // trang = null khi request không phải mở trang (AJAX, gửi form): giữ nguyên trang đang xem
    public void GhiNhan(string? userId, string? vaiTro, string ip, string userAgent, string? trang)
    {
        var bayGio = DateTime.UtcNow;
        var khoaKhach = $"k:{ip}|{userAgent}";
        var khoa = userId == null ? khoaKhach : $"u:{userId}";

        // Khách vừa đăng nhập thì không đếm thêm là khách
        if (userId != null)
        {
            _phien.TryRemove(khoaKhach, out _);
        }

        _phien.AddOrUpdate(khoa,
            _ => new PhienOnline(userId, vaiTro, ip, trang ?? "", bayGio, bayGio),
            (_, cu) => new PhienOnline(userId, vaiTro, ip, trang ?? cu.Trang,
                // Quay lại sau khi đã hết online thì tính là một lượt online mới
                bayGio - cu.HoatDongCuoi > KhoangOnline ? bayGio : cu.BatDau, bayGio));

        // Dọn phiên hết hạn mỗi phút một lần để bộ nhớ không phình ra
        var lanDonCuoi = Interlocked.Read(ref _lanDonCuoi);
        if (bayGio.Ticks - lanDonCuoi > TimeSpan.TicksPerMinute
            && Interlocked.CompareExchange(ref _lanDonCuoi, bayGio.Ticks, lanDonCuoi) == lanDonCuoi)
        {
            DonPhienHetHan(bayGio);
        }
    }

    public void XoaNguoiDung(string userId) => _phien.TryRemove($"u:{userId}", out _);

    public List<PhienOnline> LayDanhSach()
    {
        DonPhienHetHan(DateTime.UtcNow);
        return _phien.Values.ToList();
    }

    private void DonPhienHetHan(DateTime bayGio)
    {
        foreach (var cap in _phien)
        {
            if (bayGio - cap.Value.HoatDongCuoi > KhoangOnline)
            {
                // Chỉ xóa nếu phiên chưa được làm mới trong lúc đang duyệt
                _phien.TryRemove(cap);
            }
        }
    }
}
