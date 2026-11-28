using System.Net;
using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Ganss.Xss;

namespace ExamOnlineSystem.Utility;

// Nội dung câu hỏi được lưu ở một trong hai dạng:
//  - Chữ thuần (nhập từ file, dữ liệu cũ, hoặc soạn không định dạng)
//  - HTML soạn bằng Quill: bắt đầu bằng dấu hiệu DauHtml, phía sau là HTML
// Nhờ dấu hiệu này, câu hỏi chữ thuần có chứa thẻ (vd: "Thẻ <p> dùng để làm gì?") không bị hiểu nhầm là HTML.
// Mọi HTML đều được lọc cả khi lưu lẫn khi hiển thị (chống XSS).
public static class NoiDungCauHoi
{
    public const string DauHtml = "<!--ql-->"; // phải khớp với cauhoi-form.js

    private static readonly HtmlSanitizer BoLoc = TaoBoLoc();

    private static bool LaHtml(string? noiDung) =>
        noiDung != null && noiDung.StartsWith(DauHtml, StringComparison.Ordinal);

    // Chuẩn hóa giá trị gửi lên từ form trước khi lưu. Trả về "" nếu không có chữ nào;
    // HTML không có định dạng gì (chỉ gồm các đoạn chữ) được lưu thành chữ thuần.
    public static string ChuanHoaLuu(string? noiDung)
    {
        if (!LaHtml(noiDung))
        {
            return (noiDung ?? "").Trim();
        }

        var html = BoLoc.Sanitize(noiDung![DauHtml.Length..]);
        var body = PhanTich(html);
        var chu = LayChu(body);
        if (chu == "")
        {
            return "";
        }
        return KhongCoDinhDang(body) ? chu : DauHtml + html;
    }

    // HTML an toàn để hiển thị bằng Html.Raw (đặt trong phần tử có class "ql-editor") và để nạp vào trình soạn thảo
    public static string ThanhHtml(string? noiDung)
    {
        if (LaHtml(noiDung))
        {
            return BoLoc.Sanitize(noiDung![DauHtml.Length..]);
        }
        return string.Concat((noiDung ?? "").ReplaceLineEndings("\n").Split('\n')
            .Select(dong => dong.Length == 0 ? "<p><br></p>" : $"<p>{WebUtility.HtmlEncode(dong)}</p>"));
    }

    // Chữ thuần để hiển thị trong danh sách, tìm kiếm, so trùng, xuất file
    public static string ThanhChu(string? noiDung) =>
        LaHtml(noiDung) ? LayChu(PhanTich(noiDung![DauHtml.Length..])) : noiDung ?? "";

    private static IElement PhanTich(string html) => new HtmlParser().ParseDocument(html).Body!;

    // Mỗi đoạn / mục danh sách / dòng mã là một dòng chữ
    private static string LayChu(IElement body)
    {
        var sb = new StringBuilder();
        void Duyet(INode nut)
        {
            if (nut is IText chu)
            {
                sb.Append(chu.Data);
                return;
            }
            if (nut is not IElement phanTu)
            {
                return;
            }
            if (phanTu.LocalName == "br")
            {
                // <br> đứng một mình chỉ để giữ chỗ cho dòng trống
                if (phanTu.ParentElement!.ChildNodes.Length > 1) sb.Append('\n');
                return;
            }
            foreach (var con in phanTu.ChildNodes)
            {
                Duyet(con);
            }
            if (phanTu.LocalName is "p" or "li" or "blockquote" or "pre" || phanTu.ClassList.Contains("ql-code-block"))
            {
                sb.Append('\n');
            }
        }
        Duyet(body);
        return sb.ToString().Replace(' ', ' ').Trim();
    }

    private static bool KhongCoDinhDang(IElement body) =>
        body.ChildNodes.All(n => n is IElement { LocalName: "p" } p && p.Attributes.Length == 0 &&
            p.ChildNodes.All(c => c is IText || c is IElement { LocalName: "br" }));

    // Chỉ cho phép đúng các định dạng mà thanh công cụ soạn thảo tạo ra (không ảnh, liên kết, script)
    private static HtmlSanitizer TaoBoLoc()
    {
        var boLoc = new HtmlSanitizer();

        boLoc.AllowedTags.Clear();
        boLoc.AllowedTags.UnionWith(new[]
        {
            "p", "br", "strong", "b", "em", "i", "u", "s", "sub", "sup", "span", "div",
            "ol", "ul", "li", "blockquote", "pre", "code"
        });
        boLoc.AllowedAttributes.Clear();
        boLoc.AllowedAttributes.UnionWith(new[] { "class", "style", "data-list" });
        boLoc.AllowedCssProperties.Clear();
        boLoc.AllowedCssProperties.UnionWith(new[] { "color", "background-color" });
        boLoc.AllowedAtRules.Clear();
        boLoc.AllowedSchemes.Clear();

        // Chỉ giữ class của Quill, tránh mượn class của giao diện (Bootstrap) để che/giả mạo nội dung trang
        boLoc.AllowedClasses.UnionWith(new[]
        {
            "ql-align-center", "ql-align-right", "ql-align-justify",
            "ql-code-block-container", "ql-code-block", "ql-ui"
        });
        boLoc.AllowedClasses.UnionWith(Enumerable.Range(1, 8).Select(i => $"ql-indent-{i}"));
        return boLoc;
    }
}
