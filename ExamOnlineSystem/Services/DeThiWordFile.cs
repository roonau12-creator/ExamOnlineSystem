using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using static ExamOnlineSystem.Services.BangWordFile;

namespace ExamOnlineSystem.Services;

// Đọc và tạo file Word (.docx) dùng để nhập đề thi: một bảng đề thi và một bảng câu hỏi trong đề,
// cột giống hai sheet DeThi / CauHoiDeThi của file mẫu Excel.
public static class DeThiWordFile
{
    // Bảng đề thi là bảng có cột "Tên đề"; bảng câu hỏi là bảng có cột "Mã đề" nhưng không có "Tên đề"
    // (bảng tra cứu câu hỏi trong file mẫu không có cả hai nên không bị đọc).
    public static (List<BangWord> BangDe, List<BangWord> BangCau) DocBang(Stream stream)
    {
        var bangs = DocTatCaBang(stream);
        return (bangs.Where(b => CoCot(b, "tên đề")).ToList(),
                bangs.Where(b => CoCot(b, "mã đề") && !CoCot(b, "tên đề")).ToList());
    }

    // Mỗi danh sách gồm dòng tiêu đề và các dòng dữ liệu
    public static byte[] TaoFileMau(List<string[]> bangDe, List<string[]> bangCau, List<string[]> cauHois)
    {
        using var ms = new MemoryStream();
        using (var document = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
        {
            var body = new Body(
                TaoDoan("NHẬP ĐỀ THI", dam: true),
                TaoDoan("Điền vào hai bảng đầu tiên, giữ nguyên dòng tiêu đề. Xóa các dòng ví dụ trước khi nhập."),
                TaoDoan("1. Đề thi (mỗi dòng một đề). Loại đề: Trắc nghiệm / Tự luận / Kết hợp", dam: true),
                TaoBang(bangDe, new[] { 2200, 5400, 1900, 2000, 2000, 1800 }),
                TaoDoan("2. Câu hỏi trong đề (thứ tự dòng là thứ tự câu; để trống Điểm = điểm mặc định)", dam: true),
                TaoBang(bangCau, new[] { 5000, 5000, 5300 }),
                TaoDoan("Danh sách câu hỏi trong ngân hàng (chỉ để tra cứu mã câu hỏi)", dam: true),
                TaoBang(cauHois, new[] { 1200, 1400, 1500, 1300, 1100, 900, 7900 }),
                KhoA4Ngang());
            document.AddMainDocumentPart().Document = new Document(body);
        }
        return ms.ToArray();
    }
}
