namespace ExamOnlineSystem.Models.ViewModels;

// Thống kê người đang online. Mọi mốc thời gian là giờ UTC.
public class ThongKeOnlineVM
{
    public DateTime CapNhatLuc { get; set; }
    public int SoPhutOnline { get; set; }   // không hoạt động quá số phút này thì không còn tính

    public int SoQuanTri { get; set; }
    public int SoGiangVien { get; set; }
    public int SoSinhVien { get; set; }
    public int SoChuaPhanQuyen { get; set; }
    public int SoKhach { get; set; }        // chưa đăng nhập

    public int SoThanhVien => NguoiDungs.Count;
    public int TongOnline => SoThanhVien + SoKhach;

    // Tài khoản đã đăng nhập, hoạt động mới nhất ở trên
    public List<NguoiOnlineVM> NguoiDungs { get; set; } = new();
}

public class NguoiOnlineVM
{
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string? VaiTro { get; set; }
    public string Ip { get; set; } = "";
    public string Trang { get; set; } = "";
    public DateTime BatDau { get; set; }
    public DateTime HoatDongCuoi { get; set; }
}
