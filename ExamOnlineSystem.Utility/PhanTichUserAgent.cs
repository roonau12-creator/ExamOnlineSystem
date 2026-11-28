namespace ExamOnlineSystem.Utility;

public record ThongTinTruyCap(string ThietBi, string TrinhDuyet, string HeDieuHanh);

// Đoán loại thiết bị, trình duyệt và hệ điều hành từ chuỗi User-Agent. Chỉ đủ cho thống kê:
// trình duyệt có thể gửi chuỗi giả, và iPad ở chế độ "trang web cho máy tính" được tính là máy Mac.
public static class PhanTichUserAgent
{
    private const string Khac = "Khác";

    // Xét từ trên xuống: nhiều trình duyệt cũng tự nhận là Chrome / Safari nên loại cụ thể đứng trước
    private static readonly (string DauHieu, string Ten)[] TrinhDuyets =
    {
        ("coc_coc_browser", "Cốc Cốc"),
        ("Zalo", "Zalo"),
        ("FBAN", "Facebook"),
        ("FBAV", "Facebook"),
        ("Edg/", "Microsoft Edge"),
        ("EdgA/", "Microsoft Edge"),
        ("EdgiOS/", "Microsoft Edge"),
        ("Edge/", "Microsoft Edge"),
        ("OPR/", "Opera"),
        ("Opera", "Opera"),
        ("SamsungBrowser/", "Samsung Internet"),
        ("Firefox/", "Firefox"),
        ("FxiOS/", "Firefox"),
        ("Chrome/", "Chrome"),
        ("CriOS/", "Chrome"),
        ("MSIE ", "Internet Explorer"),
        ("Trident/", "Internet Explorer"),
        ("Safari/", "Safari")
    };

    // iPhone / iPad cũng ghi "like Mac OS X", Android cũng ghi "Linux" nên phải xét trước
    private static readonly (string DauHieu, string Ten)[] HeDieuHanhs =
    {
        ("Windows", "Windows"),
        ("Android", "Android"),
        ("iPhone", "iOS"),
        ("iPod", "iOS"),
        ("iPad", "iPadOS"),
        ("Mac OS X", "macOS"),
        ("CrOS", "ChromeOS"),
        ("Linux", "Linux")
    };

    private static readonly string[] DauHieuBot = { "bot", "crawl", "spider", "slurp", "facebookexternalhit" };

    public static ThongTinTruyCap PhanTich(string? userAgent)
    {
        var ua = userAgent ?? "";

        // "CUBOT" là tên một hãng điện thoại, không phải bot
        var laBot = DauHieuBot.Any(d => ua.Contains(d, StringComparison.OrdinalIgnoreCase))
                    && !Co(ua, "CUBOT");
        if (laBot)
        {
            return new ThongTinTruyCap("Bot", "Bot", Khac);
        }

        var heDieuHanh = TimTen(ua, HeDieuHanhs);
        return new ThongTinTruyCap(LoaiThietBi(ua, heDieuHanh), TimTen(ua, TrinhDuyets), heDieuHanh);
    }

    private static string LoaiThietBi(string ua, string heDieuHanh)
    {
        // Máy tính bảng Android không có chữ "Mobile"
        if (heDieuHanh == "iPadOS" || Co(ua, "Tablet") || (heDieuHanh == "Android" && !Co(ua, "Mobile")))
        {
            return "Máy tính bảng";
        }
        if (heDieuHanh is "iOS" or "Android" || Co(ua, "Mobi"))
        {
            return "Điện thoại";
        }
        return heDieuHanh is "Windows" or "macOS" or "ChromeOS" or "Linux" ? "Máy tính" : Khac;
    }

    private static string TimTen(string ua, (string DauHieu, string Ten)[] danhSach) =>
        danhSach.FirstOrDefault(x => Co(ua, x.DauHieu)).Ten ?? Khac;

    private static bool Co(string ua, string dauHieu) => ua.Contains(dauHieu, StringComparison.Ordinal);
}
