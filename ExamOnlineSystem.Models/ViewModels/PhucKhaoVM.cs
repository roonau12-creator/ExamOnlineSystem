namespace ExamOnlineSystem.Models.ViewModels;

// Điểm đề xuất cho một câu (lưu dạng JSON trên đơn cho tới khi được phê duyệt).
// DiemCu: điểm lúc đề xuất, để phát hiện điểm bị đổi nơi khác trong lúc chờ duyệt
public record DeXuatCau(int CauHoiLanThiId, int ThuTu, decimal? DiemCu, decimal? DiemMoi, string? NhanXet);

// Một dòng trong danh sách đơn phúc khảo của cán bộ
public class DonPhucKhaoItemVM
{
    public int Id { get; set; }
    public int LichThiId { get; set; }
    public string TenLichThi { get; set; } = string.Empty;
    public string TenMonHoc { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public int LanThu { get; set; }
    public DateTime NgayGui { get; set; } // UTC
    public int TrangThai { get; set; }
    public string? NguoiTiepNhanId { get; set; }
    public string? TenNguoiTiepNhan { get; set; }
    public double? DiemTruoc { get; set; }
    public double? DiemSau { get; set; }
}

// Trang xử lý một đơn
public class ChiTietPhucKhaoVM
{
    public PhucKhao Don { get; set; } = null!;
    public BaiThiChiTietVM Bai { get; set; } = null!;
    public int LichThiId { get; set; }
    public DateTime? NgayXacNhan { get; set; } // UTC
    public List<DeXuatCau> DeXuat { get; set; } = new();
    public List<PhucKhaoBuoc> CacBuoc { get; set; } = new();

    // Quyền của người đang xem (controller điền)
    public bool TiepNhanDuoc { get; set; }
    public bool DeXuatDuoc { get; set; }     // người đã tiếp nhận, đang chấm lại
    public bool TraDonDuoc { get; set; }     // trả đơn / thu hồi để người khác nhận
    public bool PheDuyetDuoc { get; set; }
    public bool LaNguoiDeXuat { get; set; }
}

// Đơn phúc khảo nhìn từ phía sinh viên: không có ghi chú nội bộ, tên người chấm hay điểm đề xuất
public class PhucKhaoSinhVienVM
{
    public int LanThiId { get; set; }
    public int LichThiId { get; set; }
    public string TenLichThi { get; set; } = string.Empty;
    public string TenMonHoc { get; set; } = string.Empty;
    public int LanThu { get; set; }
    public string LyDo { get; set; } = string.Empty;
    public int TrangThai { get; set; }
    public DateTime NgayGui { get; set; }        // UTC
    public DateTime? NgayTiepNhan { get; set; }  // UTC
    public DateTime? NgayDeXuat { get; set; }    // UTC
    public DateTime? NgayXuLy { get; set; }      // UTC
    public string? PhanHoi { get; set; }         // chỉ có sau khi phê duyệt
    public double? DiemTruoc { get; set; }
    public double? DiemSau { get; set; }
    public bool DaCongBo { get; set; }
}

// Lượt thi còn gửi được phúc khảo
public class LuotChoPhucKhaoVM
{
    public int LanThiId { get; set; }
    public int LichThiId { get; set; }
    public string TenLichThi { get; set; } = string.Empty;
    public int LanThu { get; set; }
    public double? Diem { get; set; }
    public DateTime HanGui { get; set; } // UTC
}

public class PhucKhaoCuaToiTrangVM
{
    public List<PhucKhaoSinhVienVM> Dons { get; set; } = new();
    public List<LuotChoPhucKhaoVM> ConGuiDuoc { get; set; } = new();
}

// Form "Gửi yêu cầu phúc khảo" (/Customer/PhucKhao/Create)
public class GuiPhucKhaoVM
{
    [System.ComponentModel.DataAnnotations.Display(Name = "Lượt thi")]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng chọn bài thi cần phúc khảo")]
    public int? LanThiId { get; set; }

    [System.ComponentModel.DataAnnotations.Display(Name = "Lý do phúc khảo")]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nêu lý do phúc khảo")]
    [System.ComponentModel.DataAnnotations.StringLength(1000, MinimumLength = 10, ErrorMessage = "Lý do cần từ 10 đến 1000 ký tự")]
    public string LyDo { get; set; } = string.Empty;

    // Chỉ để hiển thị: các lượt thi còn gửi được
    public List<LuotChoPhucKhaoVM> ConGuiDuoc { get; set; } = new();
}
