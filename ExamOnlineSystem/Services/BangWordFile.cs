using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using OfficeMath = DocumentFormat.OpenXml.Math.OfficeMath;

namespace ExamOnlineSystem.Services;

// Đọc và tạo bảng trong file Word (.docx), dùng chung cho các chức năng nhập dữ liệu từ Word.
public static class BangWordFile
{
    // Trả về mọi bảng có dòng tiêu đề chứa cột cotNhanDien; không bảng nào có thì trả về bảng đầu tiên;
    // file không có bảng -> danh sách rỗng.
    public static List<BangWord> DocCacBang(Stream stream, string cotNhanDien, bool giuXuongDong = false)
    {
        var bangs = DocTatCaBang(stream, giuXuongDong);
        var khop = bangs.Where(b => CoCot(b, cotNhanDien)).ToList();
        return khop.Count > 0 ? khop : bangs.Take(1).ToList();
    }

    // Mọi bảng trong file. Mỗi bảng gồm các dòng (phần tử 0 là dòng tiêu đề), mỗi dòng là mảng giá trị theo cột.
    // giuXuongDong: giữ ngắt dòng trong ô (mặc định gộp thành khoảng trắng).
    public static List<BangWord> DocTatCaBang(Stream stream, bool giuXuongDong = false)
    {
        using var document = WordprocessingDocument.Open(stream, false);
        var body = document.MainDocumentPart?.Document.Body
                   ?? throw new InvalidDataException("File Word không có nội dung");

        return body.Descendants<Table>().Select(b => DocBang(b, giuXuongDong)).ToList();
    }

    // Dòng tiêu đề của bảng có cột chứa chữ ten (không phân biệt hoa thường)
    public static bool CoCot(BangWord bang, string ten) =>
        bang.Dongs.FirstOrDefault()?
            .Any(h => h.ReplaceLineEndings(" ").Contains(ten, StringComparison.OrdinalIgnoreCase)) == true;

    private static BangWord DocBang(Table bang, bool giuXuongDong)
    {
        var dongs = new List<string[]>();
        var dongKhongHoTro = new HashSet<int>();

        // Dùng Descendants vì dòng/ô có thể nằm trong content control; loại các phần tử của bảng lồng bên trong
        foreach (var dong in bang.Descendants<TableRow>().Where(d => d.Ancestors<Table>().First() == bang))
        {
            var giaTri = new List<string>();
            foreach (var o in dong.Descendants<TableCell>().Where(c => c.Ancestors<Table>().First() == bang))
            {
                var gop = o.TableCellProperties?.VerticalMerge;
                var laOTiepNoi = gop != null && (gop.Val == null || gop.Val.Value == MergedCellValues.Continue);

                // Ô gộp dọc (vd: một mã môn học cho nhiều dòng): các dòng dưới lấy giá trị của dòng trên
                var dongTren = dongs.LastOrDefault();
                var chu = laOTiepNoi && dongTren != null && giaTri.Count < dongTren.Length
                    ? dongTren[giaTri.Count]
                    : DocChu(o, giuXuongDong);
                giaTri.Add(chu);

                if (CoNoiDungKhongPhaiChu(o))
                {
                    dongKhongHoTro.Add(dongs.Count);
                }

                // Ô gộp ngang chiếm nhiều cột: chèn ô trống để các cột phía sau không bị lệch
                var soCot = o.TableCellProperties?.GridSpan?.Val?.Value ?? 1;
                for (var i = 1; i < soCot; i++)
                {
                    giaTri.Add("");
                }
            }
            dongs.Add(giaTri.ToArray());
        }
        return new BangWord(dongs, dongKhongHoTro);
    }

    // Hình ảnh, công thức (Equation), đối tượng nhúng, ký hiệu chèn bằng Insert Symbol: không đọc được thành chữ
    private static bool CoNoiDungKhongPhaiChu(TableCell o) =>
        o.Descendants().Any(e => e is Drawing or Picture or EmbeddedObject or SymbolChar or OfficeMath);

    // Nội dung chữ của một ô: nối các đoạn, bỏ qua chữ đã xóa khi bật Track Changes
    private static string DocChu(TableCell o, bool giuXuongDong)
    {
        var sb = new StringBuilder();
        foreach (var doan in o.Descendants<Paragraph>())
        {
            foreach (var phanTu in doan.Descendants())
            {
                if (phanTu is Text t) sb.Append(t.Text);
                else if (phanTu is TabChar) sb.Append(' ');
                else if (phanTu is Break or CarriageReturn) sb.Append('\n');
                else if (phanTu is NoBreakHyphen) sb.Append('-');
            }
            sb.Append('\n');
        }

        // Gộp khoảng trắng thừa (kể cả khoảng trắng không ngắt của Word) và chuẩn hóa Unicode dựng sẵn
        var chu = giuXuongDong
            ? Regex.Replace(Regex.Replace(sb.ToString(), @"[^\S\n]+", " "), @" ?\n[ \n]*", "\n")
            : Regex.Replace(sb.ToString(), @"\s+", " ");
        return chu.Trim().Normalize();
    }

    // Đặt cuối Body: trang A4 ngang, lề 0.5 inch (bề rộng in được khoảng 15300 twip)
    public static SectionProperties KhoA4Ngang() => new(
        new PageSize { Width = 16838, Height = 11906, Orient = PageOrientationValues.Landscape },
        new PageMargin { Top = 720, Right = 720U, Bottom = 720, Left = 720U });

    public static Paragraph TaoDoan(string chu, bool dam = false)
    {
        var run = new Run();
        if (dam) run.Append(new RunProperties(new Bold()));
        run.Append(new Text(chu) { Space = SpaceProcessingModeValues.Preserve });
        return new Paragraph(run);
    }

    // Bảng có đường viền, dòng đầu in đậm, nền xanh và lặp lại khi sang trang.
    // doRongCot (đơn vị twip): không truyền thì các cột rộng bằng nhau.
    public static Table TaoBang(List<string[]> dongs, int[]? doRongCot = null)
    {
        doRongCot ??= dongs[0].Select(_ => 9000 / dongs[0].Length).ToArray();

        // Thứ tự phần tử con phải đúng schema OOXML, sai thứ tự Word sẽ báo file hỏng
        var bang = new Table(
            new TableProperties(
                new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 4 },
                    new LeftBorder { Val = BorderValues.Single, Size = 4 },
                    new BottomBorder { Val = BorderValues.Single, Size = 4 },
                    new RightBorder { Val = BorderValues.Single, Size = 4 },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4 },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 4 })),
            new TableGrid(doRongCot.Select(r => new GridColumn { Width = r.ToString() })));

        for (var i = 0; i < dongs.Count; i++)
        {
            var dong = new TableRow();
            if (i == 0) dong.Append(new TableRowProperties(new TableHeader()));
            foreach (var chu in dongs[i])
            {
                var o = new TableCell();
                if (i == 0)
                {
                    o.Append(new TableCellProperties(new Shading { Val = ShadingPatternValues.Clear, Fill = "ADD8E6" }));
                }
                o.Append(TaoDoan(chu, dam: i == 0));
                dong.Append(o);
            }
            bang.Append(dong);
        }
        return bang;
    }
}

// Dữ liệu một bảng Word. DongKhongHoTro: chỉ số các dòng có ô chứa nội dung không đọc được thành chữ.
public record BangWord(List<string[]> Dongs, HashSet<int> DongKhongHoTro);
