namespace ExamOnlineSystem.Utility;

// Giá trị của CauHoi.LoaiCauHoi. Mọi loại khác tự luận đều chấm tự động theo đáp án
public static class LoaiCauHoiMa
{
    public const int TracNghiem = 1; // một hoặc nhiều đáp án đúng
    public const int TuLuan = 2;
    public const int DungSai = 3;    // đúng hai đáp án "Đúng", "Sai", một đáp án đúng

    public const string NoiDungDung = "Đúng";
    public const string NoiDungSai = "Sai";

    // Loại đề thi: 1 = Trắc nghiệm (gồm cả câu đúng/sai), 2 = Tự luận, 3 = Kết hợp
    public static bool PhuHopDeThi(int loaiDe, int loaiCau) => loaiDe switch
    {
        1 => loaiCau != TuLuan,
        2 => loaiCau == TuLuan,
        _ => true
    };
}
