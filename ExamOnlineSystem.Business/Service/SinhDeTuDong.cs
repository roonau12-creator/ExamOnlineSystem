namespace ExamOnlineSystem.Business.Service;

// Một yêu cầu của ma trận đề: cần SoCau câu thuộc chủ đề (null = mọi chủ đề) và mức độ (null = mức bất kỳ)
public record NhomCau(int? DanhMucId, int? MucDo, int SoCau);

// Một câu có thể rút. DanhMucIds gồm danh mục chứa câu và mọi danh mục cha, nên chọn chủ đề cha gồm cả chủ đề con
public record CauUngVien(int Id, IReadOnlySet<int> DanhMucIds, int MucDo);

// Rút câu ngẫu nhiên thỏa ma trận đề, mỗi câu chỉ dùng một lần
public static class SinhDeTuDong
{
    // Chon[i]: Id các câu rút cho nhóm i; Thieu[i]: số câu còn thiếu (0 = đủ).
    // Các nhóm có thể giao nhau (chủ đề cha / con, "mức bất kỳ") nên dùng đường tăng: khi một nhóm hết câu,
    // thử đổi câu của nhóm khác sang cho nó. Nhờ vậy ma trận nào đáp ứng được thì chắc chắn tìm ra.
    public static (List<int>[] Chon, int[] Thieu) ChonCau(IReadOnlyList<CauUngVien> ungVien,
        IReadOnlyList<NhomCau> nhoms, Random random)
    {
        var xaoTron = ungVien.OrderBy(_ => random.Next()).ToArray();
        var phuHop = nhoms.Select(n => Enumerable.Range(0, xaoTron.Length)
                .Where(i => (n.DanhMucId == null || xaoTron[i].DanhMucIds.Contains(n.DanhMucId.Value))
                            && (n.MucDo == null || xaoTron[i].MucDo == n.MucDo))
                .ToArray())
            .ToArray();
        var chuCau = Enumerable.Repeat(-1, xaoTron.Length).ToArray(); // câu -> nhóm đang giữ
        var thieu = new int[nhoms.Count];

        bool Tim(int nhom, bool[] daXet)
        {
            // Ưu tiên câu chưa ai giữ, hết mới đi giành của nhóm khác
            foreach (var i in phuHop[nhom])
            {
                if (!daXet[i] && chuCau[i] < 0)
                {
                    chuCau[i] = nhom;
                    return true;
                }
            }
            foreach (var i in phuHop[nhom])
            {
                if (daXet[i] || chuCau[i] == nhom)
                {
                    continue;
                }
                daXet[i] = true;
                if (Tim(chuCau[i], daXet))
                {
                    chuCau[i] = nhom;
                    return true;
                }
            }
            return false;
        }

        for (var n = 0; n < nhoms.Count; n++)
        {
            for (var k = 0; k < nhoms[n].SoCau; k++)
            {
                if (!Tim(n, new bool[xaoTron.Length]))
                {
                    thieu[n] = nhoms[n].SoCau - k;
                    break;
                }
            }
        }

        var chon = Enumerable.Range(0, nhoms.Count)
            .Select(n => Enumerable.Range(0, xaoTron.Length).Where(i => chuCau[i] == n).Select(i => xaoTron[i].Id).ToList())
            .ToArray();
        return (chon, thieu);
    }
}
