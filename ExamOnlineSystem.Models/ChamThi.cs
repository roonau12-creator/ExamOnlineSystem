using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

// Phân công tài khoản chấm bài của một lịch thi
public class GiamKhaoLichThi
{
    [Key]
    public int Id { get; set; }

    public int LichThiId { get; set; }
    [ForeignKey(nameof(LichThiId))]
    public LichThi? LichThi { get; set; }

    public string ApplicationUserId { get; set; } = string.Empty;
    [ForeignKey(nameof(ApplicationUserId))]
    public ApplicationUser? ApplicationUser { get; set; }

    public DateTime NgayPhanCong { get; set; } = DateTime.UtcNow; // UTC
}

// Mỗi lần người chấm đặt hoặc đổi điểm một câu. Chỉ thêm, không sửa
public class LichSuDiem
{
    [Key]
    public int Id { get; set; }

    public int LanThiId { get; set; }
    [ForeignKey(nameof(LanThiId))]
    public LanThi? LanThi { get; set; }

    public int CauHoiLanThiId { get; set; }
    [ForeignKey(nameof(CauHoiLanThiId))]
    public CauHoiLanThi? CauHoiLanThi { get; set; }

    [Column(TypeName = "numeric(5,2)")]
    public decimal? DiemCu { get; set; }

    [Column(TypeName = "numeric(5,2)")]
    public decimal DiemMoi { get; set; }

    [StringLength(500)]
    public string? LyDo { get; set; }

    public bool PhucKhao { get; set; } // đổi khi xử lý phúc khảo

    // Lưu cả tên để lịch sử còn đọc được khi tài khoản đã xóa (không đặt khóa ngoại)
    [StringLength(450)]
    public string NguoiChamId { get; set; } = string.Empty;
    [StringLength(200)]
    public string TenNguoiCham { get; set; } = string.Empty;

    public DateTime ThoiDiem { get; set; } = DateTime.UtcNow; // UTC
}

// Yêu cầu phúc khảo của sinh viên cho một lượt thi
public class PhucKhao
{
    public const int SoNgayNhan = 7; // kể từ lúc xác nhận kết quả

    // Trạng thái: ChoXuLy → DaTiepNhan → ChoPheDuyet → ChapNhan / TuChoi
    public const int ChoXuLy = 0;      // chờ giám khảo tiếp nhận
    public const int ChapNhan = 1;     // đã duyệt điều chỉnh điểm
    public const int TuChoi = 2;       // đã duyệt giữ nguyên điểm
    public const int DaTiepNhan = 3;   // đang chấm lại
    public const int ChoPheDuyet = 4;

    public static bool DangMo(int trangThai) => trangThai is ChoXuLy or DaTiepNhan or ChoPheDuyet;

    [Key]
    public int Id { get; set; }

    public int LanThiId { get; set; }
    [ForeignKey(nameof(LanThiId))]
    public LanThi? LanThi { get; set; }

    [StringLength(1000)]
    public string LyDo { get; set; } = string.Empty;

    public DateTime NgayGui { get; set; } = DateTime.UtcNow; // UTC

    public int TrangThai { get; set; }

    // Người nhận đơn cũng là người đề xuất (không đặt khóa ngoại để lịch sử còn khi tài khoản bị xóa)
    [StringLength(450)]
    public string? NguoiTiepNhanId { get; set; }
    [StringLength(200)]
    public string? TenNguoiTiepNhan { get; set; }
    public DateTime? NgayTiepNhan { get; set; } // UTC

    // Đề xuất chờ phê duyệt: sinh viên không được xem
    public bool? DeXuatChapNhan { get; set; }
    [StringLength(1000)]
    public string? PhanHoiDeXuat { get; set; }
    public string? DeXuatJson { get; set; }     // List<DeXuatCau>
    public DateTime? NgayDeXuat { get; set; }   // UTC
    [StringLength(1000)]
    public string? GhiChuTraLai { get; set; }   // lý do người duyệt trả lại

    [StringLength(1000)]
    public string? PhanHoi { get; set; }

    public double? DiemTruoc { get; set; }
    public double? DiemSau { get; set; }

    [StringLength(200)]
    public string? TenNguoiXuLy { get; set; }
    public DateTime? NgayXuLy { get; set; } // UTC

    public static string TenTrangThai(int trangThai) => trangThai switch
    {
        ChapNhan => "Đã điều chỉnh điểm",
        TuChoi => "Giữ nguyên điểm",
        DaTiepNhan => "Đang chấm lại",
        ChoPheDuyet => "Chờ phê duyệt",
        _ => "Chờ tiếp nhận"
    };

    public static string Mau(int trangThai) => trangThai switch
    {
        ChapNhan => "success",
        TuChoi => "secondary",
        DaTiepNhan => "info",
        ChoPheDuyet => "primary",
        _ => "warning"
    };
}

// Nhật ký xử lý đơn phúc khảo (chỉ thêm)
public class PhucKhaoBuoc
{
    public const int TiepNhan = 1;
    public const int DeXuat = 2;
    public const int ThuHoi = 3;
    public const int TraLai = 4;
    public const int PheDuyet = 5;

    [Key]
    public int Id { get; set; }

    public int PhucKhaoId { get; set; }
    [ForeignKey(nameof(PhucKhaoId))]
    public PhucKhao? PhucKhao { get; set; }

    public int Buoc { get; set; }
    [StringLength(200)]
    public string TenNguoiThucHien { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? GhiChu { get; set; }
    public DateTime ThoiDiem { get; set; } = DateTime.UtcNow; // UTC

    public static string TenBuoc(int buoc) => buoc switch
    {
        TiepNhan => "Tiếp nhận",
        DeXuat => "Gửi đề xuất",
        ThuHoi => "Trả đơn về chờ tiếp nhận",
        TraLai => "Trả lại để chấm lại",
        PheDuyet => "Phê duyệt",
        _ => ""
    };
}
