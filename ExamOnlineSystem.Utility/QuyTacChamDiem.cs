namespace ExamOnlineSystem.Utility;

// Quy tắc tính điểm dùng chung cho chấm tự động và chấm tay
public static class QuyTacChamDiem
{
    // Điểm một câu trắc nghiệm / đúng sai.
    // Mặc định đúng khi chọn đủ và chỉ các đáp án đúng. tungPhan (chỉ áp dụng cho câu có từ 2 đáp án đúng):
    // mỗi ý đúng được cộng một phần, mỗi ý chọn sai bị trừ một phần, thấp nhất 0.
    public static decimal DiemTracNghiem(decimal diemCau, IReadOnlySet<int> dung, IReadOnlySet<int> chon, bool tungPhan)
    {
        if (dung.Count == 0)
        {
            return 0;
        }
        if (!tungPhan || dung.Count == 1)
        {
            return chon.SetEquals(dung) ? diemCau : 0;
        }
        var soDung = chon.Count(dung.Contains);
        var tiLe = (decimal)Math.Max(soDung - (chon.Count - soDung), 0) / dung.Count;
        return Math.Round(diemCau * tiLe, 2, MidpointRounding.AwayFromZero);
    }

    // Điểm cả bài; null khi còn câu tự luận đã trả lời mà chưa chấm. Câu bỏ trống được 0
    public static double? TongDiem(IEnumerable<(bool TuLuan, bool DaTraLoi, decimal? Diem)> cacCau)
    {
        decimal tong = 0;
        foreach (var c in cacCau)
        {
            if (c.Diem == null && c.TuLuan && c.DaTraLoi)
            {
                return null;
            }
            tong += c.Diem ?? 0;
        }
        return Math.Round((double)tong, 2);
    }
}
