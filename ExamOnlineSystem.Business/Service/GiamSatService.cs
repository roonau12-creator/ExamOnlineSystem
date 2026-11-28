using System.Linq.Expressions;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Phần nhận dữ liệu từ trang làm bài. Phần đọc cho người coi thi ở GiamSatService.TheoDoi.cs
public partial class GiamSatService : IGiamSatService
{
    // Mã sự kiện trình duyệt được gửi lên. Mô tả cố định ở máy chủ: không nhận chữ tự do từ thí sinh
    private static readonly Dictionary<string, (LoaiNhatKy Loai, string MoTa)> SuKienTrinhDuyet = new()
    {
        ["roi-cua-so"] = (LoaiNhatKy.RoiCuaSo, "Chuyển sang cửa sổ hoặc ứng dụng khác"),
        ["thoat-toan-man-hinh"] = (LoaiNhatKy.ThoatToanManHinh, "Thoát chế độ toàn màn hình"),
        ["khong-toan-man-hinh"] = (LoaiNhatKy.KhongToanManHinh, "Thiết bị không hỗ trợ toàn màn hình"),
        ["sao-chep"] = (LoaiNhatKy.SaoChep, "Sao chép hoặc cắt nội dung"),
        ["dan"] = (LoaiNhatKy.SaoChep, "Dán nội dung vào bài"),
        ["chuot-phai"] = (LoaiNhatKy.SaoChep, "Bấm chuột phải")
    };

    private readonly ApplicationDbContext _context;

    public GiamSatService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task GhiMoTrangAsync(int sinhVienId, int lanThiId, string ip, string trinhDuyet)
    {
        var lanThi = await LuotDangLamAsync(sinhVienId, lanThiId);
        if (lanThi == null)
        {
            return;
        }
        // IpGanNhat chỉ đặt lần đầu: đổi IP được phát hiện và ghi ở tín hiệu kế tiếp
        lanThi.IpGanNhat ??= Cat(ip, 64);
        Them(lanThi.Id, LoaiNhatKy.MoTrang, $"Mở trang làm bài ({trinhDuyet})", DateTime.UtcNow, ip);
        await _context.SaveChangesAsync();
    }

    public async Task<TinHieuVM> NhanTinHieuAsync(int sinhVienId, int lanThiId, TinHieuGuiLenVM guiLen, string ip,
        string trinhDuyet)
    {
        var bo = await _context.LanThis
            .Where(l => l.Id == lanThiId && l.SinhVienDuThi!.SinhVienId == sinhVienId)
            .Select(l => new
            {
                LanThi = l,
                ThoiLuong = l.SinhVienDuThi!.LichThi!.ThoiLuongRieng ?? l.SinhVienDuThi.LichThi.DeThi!.ThoiLuong,
                DongLuc = l.SinhVienDuThi!.LichThi!.ThoiGianKetThuc,
                l.SinhVienDuThi!.LichThi!.GiamSatWebcam
            })
            .FirstOrDefaultAsync();
        if (bo == null)
        {
            return new TinHieuVM();
        }
        var lanThi = bo.LanThi;
        var now = DateTime.UtcNow;

        // Lời nhắc thí sinh vừa bấm đã xem
        if (guiLen.DaXem.Count > 0)
        {
            var ids = guiLen.DaXem.Take(100).ToList();
            foreach (var d in await _context.NhatKyThis
                         .Where(x => x.LanThiId == lanThi.Id && ids.Contains(x.Id) && x.DaXemLuc == null)
                         .ToListAsync())
            {
                d.DaXemLuc = now;
            }
        }

        if (lanThi.TrangThai == 0)
        {
            await GhiThayDoiAsync(lanThi, guiLen, ip, bo.GiamSatWebcam, now);
            lanThi.LanCuoiTinHieu = now;
            lanThi.MatKetNoi = false;
            lanThi.IpGanNhat = Cat(ip, 64);
            lanThi.MaThietBi = LamSachMa(guiLen.ThietBi) ?? lanThi.MaThietBi;
            lanThi.TrinhDuyet = Cat(trinhDuyet, 200);
        }
        // EF chỉ ghi các cột đã đổi nên không đè lên trạng thái nộp bài / đình chỉ vừa được lưu ở nơi khác
        await _context.SaveChangesAsync();

        var han = QuyTacLuotThi.HanNop(lanThi.ThoiGianBatDau, bo.ThoiLuong, bo.DongLuc, lanThi.PhutBuThem);
        var thongBao = lanThi.TrangThai != 0
            ? new List<ThongBaoThiVM>()
            : await _context.NhatKyThis
                .Where(x => x.LanThiId == lanThi.Id && x.DaXemLuc == null &&
                            (x.Loai == LoaiNhatKy.CanhBao || x.Loai == LoaiNhatKy.CongGio))
                .OrderBy(x => x.ThoiGian)
                .Select(x => new ThongBaoThiVM { Id = x.Id, LaCanhBao = x.Loai == LoaiNhatKy.CanhBao, NoiDung = x.MoTa })
                .ToListAsync();
        return new TinHieuVM
        {
            Success = true,
            TrangThai = lanThi.TrangThai,
            ConLaiGiay = Math.Max(0, (int)Math.Floor((han - now).TotalSeconds)),
            PhutBuThem = lanThi.PhutBuThem,
            LyDoDinhChi = lanThi.LyDoDinhChi,
            ThongBao = thongBao
        };
    }

    // So tín hiệu mới với tín hiệu trước, ghi những gì khác thường
    private async Task GhiThayDoiAsync(LanThi lanThi, TinHieuGuiLenVM guiLen, string ip, bool giamSatWebcam, DateTime now)
    {
        var truoc = lanThi.LanCuoiTinHieu;
        var imLang = truoc == null ? TimeSpan.Zero : now - DateTime.SpecifyKind(truoc.Value, DateTimeKind.Utc);
        if (lanThi.MatKetNoi || imLang.TotalSeconds > QuyTacGiamSat.MatKetNoiSauGiay)
        {
            // Tác vụ nền chưa kịp ghi thì ghi bù để nhật ký luôn có đủ cặp mất / có lại
            if (!lanThi.MatKetNoi)
            {
                Them(lanThi.Id, LoaiNhatKy.MatKetNoi, "Mất tín hiệu từ trang làm bài", DateTime.SpecifyKind(truoc!.Value, DateTimeKind.Utc), lanThi.IpGanNhat);
            }
            Them(lanThi.Id, LoaiNhatKy.KetNoiLai,
                truoc == null ? "Có tín hiệu từ trang làm bài" : $"Có tín hiệu lại sau {KhoangThoiGian(imLang)}", now, ip);
        }

        if (lanThi.IpGanNhat != null && lanThi.IpGanNhat != Cat(ip, 64) &&
            !await VuaGhiAsync(lanThi.Id, LoaiNhatKy.DoiIp, QuyTacGiamSat.GiayDoiMayCachNhau, now))
        {
            Them(lanThi.Id, LoaiNhatKy.DoiIp, $"Địa chỉ IP đổi từ {lanThi.IpGanNhat} sang {ip}", now, ip);
        }

        var thietBi = LamSachMa(guiLen.ThietBi);
        if (thietBi != null && lanThi.MaThietBi != null && lanThi.MaThietBi != thietBi &&
            !await VuaGhiAsync(lanThi.Id, LoaiNhatKy.ThietBiKhac, QuyTacGiamSat.GiayDoiMayCachNhau, now))
        {
            // Máy cũ vừa gửi tín hiệu xong mà máy mới đã gửi: nhiều khả năng đang mở cùng lúc
            var cungLuc = truoc != null && imLang.TotalSeconds < QuyTacGiamSat.ChuKyTinHieuGiay * 2;
            Them(lanThi.Id, LoaiNhatKy.ThietBiKhac, cungLuc
                ? "Bài thi đang được mở đồng thời trên một trình duyệt hoặc thiết bị khác"
                : "Làm bài tiếp trên một trình duyệt hoặc thiết bị khác", now, ip);
        }

        if (giamSatWebcam && guiLen.Camera != lanThi.TrangThaiCamera &&
            guiLen.Camera is TrangThaiCamera.DangBat or TrangThaiCamera.KhongBat)
        {
            var bat = guiLen.Camera == TrangThaiCamera.DangBat;
            var loai = bat ? LoaiNhatKy.BatCamera : LoaiNhatKy.LoiCamera;
            if (!await VuaGhiAsync(lanThi.Id, loai, QuyTacGiamSat.GiaySuKienCachNhau, now))
            {
                Them(lanThi.Id, loai, bat ? "Camera đang bật" : "Camera không bật được hoặc đã bị tắt", now, ip);
            }
            lanThi.TrangThaiCamera = guiLen.Camera;
        }
    }

    public async Task<bool> GhiSuKienAsync(int sinhVienId, int lanThiId, string? ma)
    {
        if (ma == null || !SuKienTrinhDuyet.TryGetValue(ma, out var suKien))
        {
            return false;
        }
        var lanThi = await LuotDangLamAsync(sinhVienId, lanThiId);
        if (lanThi == null)
        {
            return false;
        }
        var now = DateTime.UtcNow;
        var moTa = suKien.MoTa;
        if (suKien.Loai == LoaiNhatKy.SaoChep && await _context.SinhVienDuThis
                .AnyAsync(x => x.Id == lanThi.SinhVienDuThiId && x.LichThi!.ChanSaoChep))
        {
            moTa += " (đã bị chặn)";
        }
        // Chặn ghi dồn: cùng mô tả trong vài giây, hoặc quá nhiều dòng cùng loại
        var tu = now.AddSeconds(-QuyTacGiamSat.GiaySuKienCachNhau);
        if (await _context.NhatKyThis.AnyAsync(x => x.LanThiId == lanThi.Id && x.Loai == suKien.Loai && x.ThoiGian > tu && x.MoTa == moTa) ||
            await _context.NhatKyThis.CountAsync(x => x.LanThiId == lanThi.Id && x.Loai == suKien.Loai) >= QuyTacGiamSat.SuKienToiDaMoiLoai)
        {
            return true;
        }
        Them(lanThi.Id, suKien.Loai, moTa, now, lanThi.IpGanNhat);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DuocNhanAnhAsync(int sinhVienId, int lanThiId)
    {
        var tu = DateTime.UtcNow.AddSeconds(-QuyTacGiamSat.AnhCachNhauGiay);
        return await _context.LanThis.AnyAsync(l => l.Id == lanThiId && l.TrangThai == 0 &&
                                                     l.SinhVienDuThi!.SinhVienId == sinhVienId &&
                                                     l.SinhVienDuThi.LichThi!.GiamSatWebcam) &&
               !await _context.AnhGiamSats.AnyAsync(a => a.LanThiId == lanThiId && a.ThoiGian > tu) &&
               await _context.AnhGiamSats.CountAsync(a => a.LanThiId == lanThiId) < QuyTacGiamSat.AnhToiDaMoiLuot;
    }

    public async Task LuuAnhAsync(int lanThiId, string tenFile, LyDoChupAnh lyDo)
    {
        _context.AnhGiamSats.Add(new AnhGiamSat
        {
            LanThiId = lanThiId,
            TenFile = tenFile,
            LyDo = Enum.IsDefined(lyDo) ? lyDo : LyDoChupAnh.DinhKy,
            ThoiGian = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();
    }

    public async Task DanhDauMatKetNoiAsync()
    {
        var moc = DateTime.UtcNow.AddSeconds(-QuyTacGiamSat.MatKetNoiSauGiay);
        // Chưa từng có tín hiệu (trình duyệt tắt JavaScript, đóng ngay sau khi mở đề) thì tính từ lúc bắt đầu
        Expression<Func<LanThi, bool>> imLang = l =>
            l.TrangThai == 0 && !l.MatKetNoi && (l.LanCuoiTinHieu ?? l.ThoiGianBatDau) < moc;
        var ds = await _context.LanThis.Where(imLang)
            .Select(l => new { l.Id, Cuoi = l.LanCuoiTinHieu, l.IpGanNhat })
            .ToListAsync();
        foreach (var l in ds)
        {
            // Đổi cờ có điều kiện: tín hiệu vừa tới trong lúc này thì không ghi mất kết nối
            if (await _context.LanThis.Where(x => x.Id == l.Id).Where(imLang)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.MatKetNoi, true)) == 0)
            {
                continue;
            }
            Them(l.Id, LoaiNhatKy.MatKetNoi, l.Cuoi == null
                ? "Không nhận được tín hiệu nào từ trang làm bài"
                : $"Mất tín hiệu từ trang làm bài (lần cuối lúc {DateTime.SpecifyKind(l.Cuoi.Value, DateTimeKind.Utc).ToLocalTime():HH:mm:ss})",
                DateTime.UtcNow, l.IpGanNhat);
            await _context.SaveChangesAsync();
        }
    }

    // ===== Dùng chung =====

    private Task<LanThi?> LuotDangLamAsync(int sinhVienId, int lanThiId) =>
        _context.LanThis.FirstOrDefaultAsync(l => l.Id == lanThiId && l.TrangThai == 0 &&
                                                   l.SinhVienDuThi!.SinhVienId == sinhVienId);

    private void Them(int lanThiId, LoaiNhatKy loai, string moTa, DateTime luc, string? ip) =>
        _context.NhatKyThis.Add(new NhatKyThi
        {
            LanThiId = lanThiId,
            Loai = loai,
            MoTa = Cat(moTa, 500),
            ThoiGian = luc,
            IpAddress = ip == null ? null : Cat(ip, 64)
        });

    private Task<bool> VuaGhiAsync(int lanThiId, LoaiNhatKy loai, int giay, DateTime now)
    {
        var tu = now.AddSeconds(-giay);
        return _context.NhatKyThis.AnyAsync(x => x.LanThiId == lanThiId && x.Loai == loai && x.ThoiGian > tu);
    }

    private static string Cat(string s, int toiDa) => s.Length <= toiDa ? s : s[..toiDa];

    // Mã thiết bị do trình duyệt sinh: chỉ nhận chữ, số, gạch ngang
    private static string? LamSachMa(string? ma) =>
        !string.IsNullOrEmpty(ma) && ma.Length <= 64 && ma.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ? ma : null;

    private static string KhoangThoiGian(TimeSpan t) =>
        t.TotalMinutes < 1 ? $"{(int)t.TotalSeconds} giây" : $"{(int)t.TotalMinutes} phút {t.Seconds} giây";
}
