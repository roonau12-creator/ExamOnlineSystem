using System.Globalization;

namespace ExamOnlineSystem.Models.ViewModels;

// Dữ liệu dùng chung cho khung trang cổng sinh viên (thanh bên + thanh trên cùng)
public class CongSinhVienLayoutVM
{
    public bool CoHoSo { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaLop { get; set; }
    public string? TenKhoa { get; set; }
    public string? AnhDaiDien { get; set; } // tên file, dùng làm phiên bản ảnh để trình duyệt không giữ ảnh cũ
    public bool CoAnhDaiDien => !string.IsNullOrEmpty(AnhDaiDien);
    public ChuongThongBaoVM Chuong { get; set; } = new();

    public string ChuCai => HienThiCong.ChuCai(HoTen);
}

// Một mục breadcrumb (Url = null: trang hiện tại)
public record MucDuongDan(string Ten, string? Url = null);

// Partial _TheChiSo: thẻ chỉ số trên các trang tổng quan. Tone: blue | green | red | orange | violet | gray | navy
public record TheChiSoVM(string Nhan, string GiaTri, string Icon, string Tone, string? GhiChu = null);

// Partial _TrangThaiRong
public record TrangThaiRongVM(string Icon, string TieuDe, string? MoTa = null);

// Partial _LichThiJson: dữ liệu cho lịch tháng (student.js)
public record LichJsonVM(string Id, IEnumerable<SinhVienLichThiItem> LichThis);

// Partial _ChiTietLichModal: id của modal
public record ChiTietLichModalVM(string Id);

// Trạng thái lịch thi nhìn từ phía sinh viên
public enum TrangThaiLichSV { SapDienRa, DangDienRa, DaKetThuc, DaHuy }

// Nhóm của trang "Bài thi của tôi"
public enum NhomBaiThi { SapThi, DangLam, DaNop, CoKetQua, KhongDuThi }

public static class HienThiCong
{
    private static readonly CultureInfo Vi = new("vi-VN");

    public static string ChuCai(string? hoTen) =>
        (hoTen ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault()?.Substring(0, 1).ToUpper() ?? "?";

    public static TrangThaiLichSV TrangThai(SinhVienLichThiItem l, DateTime nowUtc) =>
        l.DaHuy ? TrangThaiLichSV.DaHuy
        : nowUtc < l.ThoiGianBatDau ? TrangThaiLichSV.SapDienRa
        : nowUtc < l.DongLuc ? TrangThaiLichSV.DangDienRa
        : TrangThaiLichSV.DaKetThuc;

    public static string Ten(TrangThaiLichSV t) => t switch
    {
        TrangThaiLichSV.SapDienRa => "Sắp diễn ra",
        TrangThaiLichSV.DangDienRa => "Đang diễn ra",
        TrangThaiLichSV.DaKetThuc => "Đã kết thúc",
        _ => "Đã hủy"
    };

    // Giá trị lọc trên trang (data-status)
    public static string Ma(TrangThaiLichSV t) => t switch
    {
        TrangThaiLichSV.SapDienRa => "upcoming",
        TrangThaiLichSV.DangDienRa => "live",
        TrangThaiLichSV.DaKetThuc => "done",
        _ => "cancel"
    };

    public static string LopBadge(TrangThaiLichSV t) => "sp-badge sp-badge-" + Ma(t);

    // Vào thi được ngay: lịch đang mở và còn lượt
    public static bool VaoThiDuoc(SinhVienLichThiItem l, DateTime nowUtc) =>
        TrangThai(l, nowUtc) == TrangThaiLichSV.DangDienRa && l.ConDuocThi;

    public static NhomBaiThi Nhom(SinhVienLichThiItem l, DateTime nowUtc)
    {
        var t = TrangThai(l, nowUtc);
        if (l.TrangThai == 1 && !l.DaHuy) return NhomBaiThi.DangLam;
        if (l.SoLuotDaDong > 0 || l.TrangThai == 2) return l.DaCongBo ? NhomBaiThi.CoKetQua : NhomBaiThi.DaNop;
        if (t is TrangThaiLichSV.SapDienRa or TrangThaiLichSV.DangDienRa) return NhomBaiThi.SapThi;
        return NhomBaiThi.KhongDuThi;
    }

    public static string Ten(NhomBaiThi n) => n switch
    {
        NhomBaiThi.SapThi => "Sắp thi",
        NhomBaiThi.DangLam => "Đang làm bài",
        NhomBaiThi.DaNop => "Đã nộp, chờ kết quả",
        NhomBaiThi.CoKetQua => "Đã có kết quả",
        _ => "Không dự thi"
    };

    public static string LopBadge(NhomBaiThi n) => n switch
    {
        NhomBaiThi.SapThi => "sp-badge sp-badge-upcoming",
        NhomBaiThi.DangLam => "sp-badge sp-badge-live",
        NhomBaiThi.DaNop => "sp-badge sp-badge-review",
        NhomBaiThi.CoKetQua => "sp-badge sp-badge-pass",
        _ => "sp-badge sp-badge-done"
    };

    // Đạt / không đạt (null: chưa có điểm công bố)
    public static string LopKetQua(bool? dat) => dat switch
    {
        true => "sp-badge sp-badge-pass",
        false => "sp-badge sp-badge-fail",
        _ => "sp-badge sp-badge-pending"
    };

    public static string TenKetQua(bool? dat) => dat switch { true => "Đạt", false => "Không đạt", _ => "Chưa có" };

    // Phúc khảo: trạng thái → lớp nhãn
    public static string LopPhucKhao(int trangThai) => trangThai switch
    {
        PhucKhao.ChapNhan => "sp-badge sp-badge-pass",
        PhucKhao.TuChoi => "sp-badge sp-badge-fail",
        PhucKhao.DaTiepNhan => "sp-badge sp-badge-review",
        PhucKhao.ChoPheDuyet => "sp-badge sp-badge-violet",
        _ => "sp-badge sp-badge-pending"
    };

    // "vừa xong", "5 phút trước", "hôm qua 14:20", "12/11/2026 08:00"
    public static string TuongDoi(DateTime utc, DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        var tg = now - utc;
        var local = utc.ToLocalTime();
        if (tg.TotalMinutes < 1) return "vừa xong";
        if (tg.TotalMinutes < 60) return $"{(int)tg.TotalMinutes} phút trước";
        if (tg.TotalHours < 24 && local.Date == DateTime.Now.Date) return $"{(int)tg.TotalHours} giờ trước";
        if (local.Date == DateTime.Now.Date.AddDays(-1)) return "hôm qua " + local.ToString("HH:mm");
        if (tg.TotalDays < 7) return $"{(int)Math.Ceiling(tg.TotalDays)} ngày trước";
        return local.ToString("dd/MM/yyyy HH:mm");
    }

    // "còn 2 ngày 3 giờ", "còn 45 phút"
    public static string ConLai(DateTime mocUtc, DateTime? nowUtc = null)
    {
        var tg = mocUtc - (nowUtc ?? DateTime.UtcNow);
        if (tg.TotalDays >= 1) return $"còn {(int)tg.TotalDays} ngày {tg.Hours} giờ";
        if (tg.TotalHours >= 1) return $"còn {(int)tg.TotalHours} giờ {tg.Minutes} phút";
        return $"còn {Math.Max(1, (int)Math.Ceiling(tg.TotalMinutes))} phút";
    }

    public static string Thu(DateTime local)
    {
        var s = local.ToString("dddd", Vi);
        return char.ToUpper(s[0]) + s[1..];
    }

    public static string NgayDayDu(DateTime local) => local.ToString("dddd, dd/MM/yyyy", Vi);

    public static string TenLoaiDe(int loai) => loai switch { 1 => "Trắc nghiệm", 2 => "Tự luận", 3 => "Kết hợp", _ => "—" };

    // Dữ liệu cho hộp thoại "Chi tiết lịch thi" (student.js điền vào [data-f]). Không chứa gì nhạy cảm.
    public static Dictionary<string, object?> ChiTietJson(SinhVienLichThiItem l, DateTime nowUtc, string urlChiTiet, string urlVaoThi)
    {
        var t = TrangThai(l, nowUtc);
        var bd = l.ThoiGianBatDau.ToLocalTime();
        var kt = l.ThoiGianKetThuc.ToLocalTime();
        return new()
        {
            ["ma"] = l.MaLichThi,
            ["ten"] = l.TenLichThi,
            ["mon"] = $"{l.TenMonHoc} ({l.MaMonHoc})",
            ["de"] = $"{l.TenDeThi} · {TenLoaiDe(l.LoaiDeThi)}",
            ["ngay"] = $"{Thu(bd)}, {bd:dd/MM/yyyy}",
            ["gio"] = $"{bd:HH:mm} – {kt:HH:mm}",
            ["thoiLuong"] = $"{l.ThoiLuong} phút",
            ["soCau"] = l.SoCauHoi > 0 ? $"{l.SoCauHoi} câu · {l.TongDiem:0.##} điểm" : $"{l.TongDiem:0.##} điểm",
            ["diemDat"] = $"{l.DiemDat:0.##} / 10",
            ["luot"] = l.SoLanThiToiDa > 1 ? $"{l.SoLuotDaDong}/{l.SoLanThiToiDa} lượt đã dùng" : (l.SoLuotDaDong > 0 ? "1/1 lượt đã dùng" : "1 lượt"),
            ["phong"] = l.PhongThi ?? "Thi trực tuyến",
            ["sbd"] = l.SoBaoDanh?.ToString("000"),
            ["giaoVien"] = string.IsNullOrEmpty(l.GiaoVien) ? null : l.GiaoVien,
            ["ghiChu"] = string.IsNullOrWhiteSpace(l.GhiChu) ? null : l.GhiChu,
            ["lyDoHuy"] = l.DaHuy ? l.LyDoHuy : null,
            ["trangThai"] = Ten(t),
            ["lopTrangThai"] = LopBadge(t),
            ["urlChiTiet"] = urlChiTiet,
            ["urlVaoThi"] = urlVaoThi,
            ["vaoThi"] = VaoThiDuoc(l, nowUtc),
            ["nhanVaoThi"] = l.TrangThai == 1 ? "Tiếp tục làm bài" : l.SoLuotDaDong > 0 ? "Thi lại" : "Vào thi"
        };
    }
}
