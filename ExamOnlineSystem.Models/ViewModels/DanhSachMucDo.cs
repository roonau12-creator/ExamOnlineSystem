namespace ExamOnlineSystem.Models.ViewModels;

// Tra cứu mức độ khó theo Id, đã sắp từ dễ đến khó
public class DanhSachMucDo
{
    public DanhSachMucDo(IEnumerable<MucDoKho> mucDos)
    {
        TatCa = mucDos.OrderBy(m => m.ThuTu).ThenBy(m => m.Id).ToList();
    }

    public IReadOnlyList<MucDoKho> TatCa { get; }

    private MucDoKho? Tim(int id) => TatCa.FirstOrDefault(m => m.Id == id);

    public string Ten(int id) => Tim(id)?.TenMucDo ?? "—";

    public string Mau(int id) => Tim(id)?.MauSac ?? "secondary";

    // Bậc từ 1 (dễ nhất) dùng để sắp xếp; 0 = không có
    public int Bac(int id)
    {
        for (var i = 0; i < TatCa.Count; i++)
        {
            if (TatCa[i].Id == id)
            {
                return i + 1;
            }
        }
        return 0;
    }
}
