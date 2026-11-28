namespace ExamOnlineSystem.Models;

// Số lượt thi của một sinh viên trong một kỳ thi (dùng chung cho trang thí sinh và lúc mở đề)
public static class QuyTacLuotThi
{
    public const int LanThiBiDinhChi = 3; // giá trị LanThi.TrangThai

    // trangThaiDuThi: SinhVienDuThi.TrangThai (2 = đã nộp); dữ liệu cũ có thể đã nộp mà không có dòng lượt thi
    public static int SoLuotConLai(int trangThaiDuThi, int soLuotDaDong, int toiDa) =>
        Math.Max(toiDa - Math.Max(soLuotDaDong, trangThaiDuThi == 2 ? 1 : 0), 0);

    // Giờ phải nộp (UTC): hết thời lượng làm bài hoặc giờ đóng kỳ thi (vào muộn), cộng giờ giám thị bù thêm
    public static DateTime HanNop(DateTime batDau, int thoiLuong, DateTime dongLuc, int phutBuThem)
    {
        var theoThoiLuong = DateTime.SpecifyKind(batDau, DateTimeKind.Utc).AddMinutes(thoiLuong);
        dongLuc = DateTime.SpecifyKind(dongLuc, DateTimeKind.Utc);
        return (theoThoiLuong < dongLuc ? theoThoiLuong : dongLuc).AddMinutes(phutBuThem);
    }

    // Còn vào thi được: chưa bị đình chỉ, và chưa nộp bài hoặc còn lượt
    public static bool ConDuocThi(int trangThaiDuThi, int soLuotDaDong, bool biDinhChi, int toiDa) =>
        !biDinhChi && (trangThaiDuThi != 2 || SoLuotConLai(trangThaiDuThi, soLuotDaDong, toiDa) > 0);
}
