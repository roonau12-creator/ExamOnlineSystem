using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using ExamOnlineSystem.Models;
using static ExamOnlineSystem.Services.BangWordFile;

namespace ExamOnlineSystem.Services;

// Đọc và tạo file Word (.docx) dùng để nhập danh mục câu hỏi. Dữ liệu nằm trong một bảng, dòng đầu là tiêu đề.
public static class DanhMucCauHoiWordFile
{
    // Trả về các dòng của bảng dữ liệu (phần tử 0 là dòng tiêu đề), mỗi dòng là mảng giá trị theo cột.
    // Chọn bảng đầu tiên có cột "Tên danh mục", không có thì lấy bảng đầu tiên; file không có bảng -> null.
    public static List<string[]>? DocBang(Stream stream) =>
        DocCacBang(stream, "tên danh mục").FirstOrDefault()?.Dongs;

    public static byte[] TaoFileMau(IReadOnlyList<MonHoc> monHocs)
    {
        var maMau = monHocs.FirstOrDefault()?.MaMonHoc ?? "";
        var mau = new List<string[]>
        {
            new[] { "Mã môn học", "Tên danh mục", "Danh mục cha", "Mô tả" },
            new[] { maMau, "Chương 1", "", "Danh mục gốc (để trống cột Danh mục cha)" },
            new[] { maMau, "Bài 1.1", "Chương 1", "Danh mục cấp 2" },
            new[] { maMau, "Phần 1.1.a", "Chương 1 > Bài 1.1", "Danh mục cấp 3: ghi đủ đường dẫn, ngăn cách bằng >" }
        };

        var thamKhao = new List<string[]> { new[] { "Mã môn học", "Tên môn học" } };
        thamKhao.AddRange(monHocs.Select(m => new[] { m.MaMonHoc, m.TenMonHoc }));

        using var ms = new MemoryStream();
        using (var document = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
        {
            var body = new Body(
                TaoDoan("NHẬP DANH MỤC CÂU HỎI", dam: true),
                TaoDoan("Điền dữ liệu vào bảng dưới đây, giữ nguyên dòng tiêu đề. Xóa các dòng ví dụ trước khi nhập."),
                TaoBang(mau),
                TaoDoan("Danh sách môn học (chỉ để tra cứu mã)", dam: true),
                TaoBang(thamKhao));
            document.AddMainDocumentPart().Document = new Document(body);
        }
        return ms.ToArray();
    }
}
