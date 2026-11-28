using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using static ExamOnlineSystem.Services.BangWordFile;

namespace ExamOnlineSystem.Services;

// Tạo file Word (.docx) mẫu dùng để nhập câu hỏi: mỗi dòng của bảng là một câu hỏi, cột giống file mẫu Excel.
public static class CauHoiWordFile
{
    // Độ rộng 12 cột (twip), vừa khổ A4 ngang với lề 0.5 inch
    private static readonly int[] DoRongCot =
        { 1100, 1800, 2900, 1100, 1000, 650, 1100, 1100, 1100, 1100, 900, 1500 };

    // bangMau: dòng tiêu đề + các dòng ví dụ; danhMucs: bảng tra cứu (dòng đầu là tiêu đề)
    public static byte[] TaoFileMau(List<string[]> bangMau, List<string[]> danhMucs)
    {
        using var ms = new MemoryStream();
        using (var document = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
        {
            var body = new Body(
                TaoDoan("NHẬP CÂU HỎI", dam: true),
                TaoDoan("Điền mỗi câu hỏi vào một dòng của bảng đầu tiên, giữ nguyên dòng tiêu đề. " +
                        "Xóa các dòng ví dụ trước khi nhập. Chỉ nhập chữ, không chèn hình ảnh hoặc công thức."),
                TaoBang(bangMau, DoRongCot),
                TaoDoan("Danh sách danh mục (chỉ để tra cứu mã môn học và đường dẫn danh mục)", dam: true),
                TaoBang(danhMucs),
                KhoA4Ngang());
            document.AddMainDocumentPart().Document = new Document(body);
        }
        return ms.ToArray();
    }
}
