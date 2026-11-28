using ClosedXML.Excel;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace ExamOnlineSystem.Services;

// Một cột báo cáo. RongPdf: bề rộng trên trang PDF (cm); 0 = chỉ có trong file Excel
public record CotBaoCao(string Ten, double RongPdf, bool Giua = false);

// Báo cáo dạng bảng, xuất được ra Excel và PDF từ cùng một dữ liệu.
// Mỗi dòng có đúng số ô bằng số cột; ô nhận chuỗi, số hoặc null
public class BaoCaoBang
{
    public string TieuDe { get; init; } = string.Empty;
    public string TenTrang { get; init; } = "KetQua"; // tên trang tính Excel
    public List<string> DongDau { get; } = new();   // thông tin dưới tiêu đề
    public List<string> DongCuoi { get; } = new();  // tổng kết dưới bảng
    public List<CotBaoCao> Cot { get; } = new();
    public List<object?[]> Dong { get; } = new();

    public const string LoaiExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string LoaiPdf = "application/pdf";

    public byte[] Excel() => Excel(this);

    public byte[] Pdf() => Pdf(this);

    // Mỗi bảng một trang tính
    public static byte[] Excel(params BaoCaoBang[] cacBang)
    {
        using var workbook = new XLWorkbook();
        foreach (var bang in cacBang)
        {
            bang.GhiTrang(workbook.Worksheets.Add(bang.TenTrang));
        }
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private void GhiTrang(IXLWorksheet ws)
    {
        var dong = 1;
        foreach (var chu in DongDau.Prepend(TieuDe))
        {
            // SetValue ghi dạng chữ: nội dung bắt đầu bằng "=" không thành công thức
            ws.Cell(dong, 1).SetValue(chu);
            ws.Range(dong, 1, dong, Cot.Count).Merge();
            dong++;
        }
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);

        var dauBang = dong + 1;
        for (var c = 0; c < Cot.Count; c++)
        {
            ws.Cell(dauBang, c + 1).SetValue(Cot[c].Ten);
        }
        ws.Range(dauBang, 1, dauBang, Cot.Count).Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.LightBlue);
        for (var r = 0; r < Dong.Count; r++)
        {
            for (var c = 0; c < Cot.Count; c++)
            {
                var o = ws.Cell(dauBang + 1 + r, c + 1);
                switch (Dong[r][c])
                {
                    case null: break;
                    case int i: o.SetValue(i); break;
                    case double d: o.SetValue(d); break;
                    default: o.SetValue(Dong[r][c]!.ToString()); break; // giữ số 0 đầu của mã
                }
                if (Cot[c].Giua)
                {
                    o.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                }
            }
        }
        var bang = ws.Range(dauBang, 1, dauBang + Dong.Count, Cot.Count);
        bang.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorder(XLBorderStyleValues.Thin);
        // Căn bề rộng theo bảng, không theo các dòng tiêu đề đã gộp ô
        ws.Columns(1, Cot.Count).AdjustToContents(dauBang, dauBang + Dong.Count, 6, 60);

        var cuoi = dauBang + Dong.Count + 2;
        foreach (var chu in DongCuoi)
        {
            ws.Cell(cuoi, 1).SetValue(chu);
            ws.Range(cuoi, 1, cuoi, Cot.Count).Merge();
            cuoi++;
        }
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 0);
    }

    // Các bảng nối tiếp nhau, tiêu đề bảng đầu là tiêu đề tài liệu
    public static byte[] Pdf(params BaoCaoBang[] cacBang)
    {
        PhongChuPdf.DangKy();
        var doc = new Document();
        doc.Info.Title = cacBang[0].TieuDe;
        var chuan = doc.Styles[StyleNames.Normal]!;
        chuan.Font.Name = PhongChuPdf.Ten;
        chuan.Font.Size = 9;

        var trang = doc.AddSection();
        trang.PageSetup = doc.DefaultPageSetup.Clone();
        // A4 ngang, phần in được rộng 27,7 cm. Đặt thẳng bề rộng / cao vì chỉ đặt Orientation thì trang vẫn dọc
        trang.PageSetup.PageWidth = Unit.FromCentimeter(29.7);
        trang.PageSetup.PageHeight = Unit.FromCentimeter(21);
        trang.PageSetup.Orientation = Orientation.Portrait;
        trang.PageSetup.LeftMargin = trang.PageSetup.RightMargin = Unit.FromCentimeter(1);
        trang.PageSetup.TopMargin = Unit.FromCentimeter(1.2);
        trang.PageSetup.BottomMargin = Unit.FromCentimeter(1.5);
        trang.PageSetup.FooterDistance = Unit.FromCentimeter(0.6);

        var soTrang = trang.Footers.Primary.AddParagraph();
        soTrang.Format.Alignment = ParagraphAlignment.Right;
        soTrang.AddText($"Xuất lúc {DateTime.Now:dd/MM/yyyy HH:mm} · Trang ");
        soTrang.AddPageField();
        soTrang.AddText(" / ");
        soTrang.AddNumPagesField();

        for (var i = 0; i < cacBang.Length; i++)
        {
            cacBang[i].GhiBang(trang, laBangDau: i == 0);
        }

        var ve = new PdfDocumentRenderer { Document = doc };
        ve.RenderDocument();
        using var ms = new MemoryStream();
        ve.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }

    private void GhiBang(Section trang, bool laBangDau)
    {
        var tieuDe = trang.AddParagraph(TieuDe);
        tieuDe.Format.Font.Size = laBangDau ? 14 : 12;
        tieuDe.Format.Font.Bold = true;
        tieuDe.Format.SpaceBefore = Unit.FromPoint(laBangDau ? 0 : 12);
        tieuDe.Format.SpaceAfter = Unit.FromPoint(4);
        tieuDe.Format.KeepWithNext = true;
        foreach (var chu in DongDau)
        {
            trang.AddParagraph(chu);
        }
        trang.AddParagraph().Format.SpaceAfter = Unit.FromPoint(2);

        var cot = Cot.Select((c, i) => (Cot: c, Vitri: i)).Where(x => x.Cot.RongPdf > 0).ToList();
        var bang = trang.AddTable();
        bang.Borders.Width = 0.5;
        bang.Borders.Color = Colors.Gray;
        bang.TopPadding = bang.BottomPadding = Unit.FromPoint(2);
        foreach (var x in cot)
        {
            var c = bang.AddColumn(Unit.FromCentimeter(x.Cot.RongPdf));
            c.Format.Alignment = x.Cot.Giua ? ParagraphAlignment.Center : ParagraphAlignment.Left;
        }
        var dau = bang.AddRow();
        dau.HeadingFormat = true; // lặp lại ở mỗi trang
        dau.Format.Font.Bold = true;
        dau.Shading.Color = Colors.LightBlue;
        for (var i = 0; i < cot.Count; i++)
        {
            dau.Cells[i].AddParagraph(cot[i].Cot.Ten);
        }
        foreach (var d in Dong)
        {
            var hang = bang.AddRow();
            for (var i = 0; i < cot.Count; i++)
            {
                var chu = d[cot[i].Vitri] switch
                {
                    null => "",
                    double so => so.ToString("0.##"),
                    var o => o.ToString() ?? ""
                };
                hang.Cells[i].AddParagraph(chu);
            }
        }
        if (Dong.Count == 0)
        {
            trang.AddParagraph("Không có dữ liệu.");
        }
        trang.AddParagraph().Format.SpaceAfter = Unit.FromPoint(2);
        foreach (var chu in DongCuoi)
        {
            trang.AddParagraph(chu);
        }
    }
}

// PDFsharp cần được chỉ file phông. Dùng Arial của Windows (đủ chữ tiếng Việt); Linux dùng DejaVu hoặc Liberation
public class PhongChuPdf : IFontResolver
{
    public const string Ten = "Arial";

    private static readonly object Khoa = new();

    // Mỗi kiểu chữ: các tên file có thể dùng, theo thứ tự ưu tiên
    private static readonly Dictionary<string, string[]> Tep = new()
    {
        ["thuong"] = new[] { "arial.ttf", "DejaVuSans.ttf", "LiberationSans-Regular.ttf" },
        ["dam"] = new[] { "arialbd.ttf", "DejaVuSans-Bold.ttf", "LiberationSans-Bold.ttf" },
        ["nghieng"] = new[] { "ariali.ttf", "DejaVuSans-Oblique.ttf", "LiberationSans-Italic.ttf" },
        ["damnghieng"] = new[] { "arialbi.ttf", "DejaVuSans-BoldOblique.ttf", "LiberationSans-BoldItalic.ttf" }
    };

    private static readonly string[] ThuMuc =
    {
        Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
        "/usr/share/fonts/truetype/dejavu",
        "/usr/share/fonts/truetype/liberation"
    };

    public static void DangKy()
    {
        lock (Khoa)
        {
            GlobalFontSettings.FontResolver ??= new PhongChuPdf();
        }
    }

    public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) =>
        new(bold ? italic ? "damnghieng" : "dam" : italic ? "nghieng" : "thuong");

    public byte[] GetFont(string faceName)
    {
        var duongDan = (from ten in Tep[faceName]
                        from thuMuc in ThuMuc
                        where !string.IsNullOrEmpty(thuMuc)
                        let p = Path.Combine(thuMuc, ten)
                        where File.Exists(p)
                        select p).FirstOrDefault()
                       ?? throw new FileNotFoundException("Không tìm thấy phông Arial, DejaVu hoặc Liberation để tạo PDF");
        return File.ReadAllBytes(duongDan);
    }
}
