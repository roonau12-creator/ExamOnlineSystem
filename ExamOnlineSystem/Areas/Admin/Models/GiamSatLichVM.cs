using ExamOnlineSystem.Models;
using ExamOnlineSystem.Services;

namespace ExamOnlineSystem.Areas.Admin.Models;

// Khung của trang theo dõi một lịch thi (danh sách thí sinh tải bằng AJAX)
public class GiamSatLichVM
{
    public LichThi LichThi { get; set; } = null!;
    public List<(int Id, string MaPhong)> Phongs { get; set; } = new();
    public PhamViGiamSat PhamVi { get; set; } = PhamViGiamSat.Khong;
    public bool QuanLy { get; set; }   // thao tác được mọi phòng
}
