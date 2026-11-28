namespace ExamOnlineSystem.Utility;

public static class ChiaDiem
{
    // Chia tổng điểm theo trọng số, làm tròn 2 chữ số mà tổng vẫn khớp đúng:
    // làm tròn xuống từng phần rồi phát số xu còn dư cho các phần bị cắt nhiều nhất.
    // Trọng số cộng lại bằng 0 thì mọi phần bằng 0.
    public static decimal[] TheoTrongSo(IReadOnlyList<decimal> trongSo, decimal tong)
    {
        var tongTrongSo = trongSo.Sum();
        if (tongTrongSo <= 0)
        {
            return new decimal[trongSo.Count];
        }

        var xu = trongSo.Select(t => t * tong * 100 / tongTrongSo).ToArray();
        var lamTron = xu.Select(Math.Floor).ToArray();
        var conDu = (int)(Math.Round(tong * 100) - lamTron.Sum());
        foreach (var i in Enumerable.Range(0, xu.Length).OrderByDescending(i => xu[i] - lamTron[i]).Take(conDu))
        {
            lamTron[i] += 1;
        }
        return lamTron.Select(x => x / 100).ToArray();
    }
}
