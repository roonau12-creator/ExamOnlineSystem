using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExamOnlineSystem.Models;

// Loại dòng nhật ký của một lượt thi. Giá trị số được lưu trong database nên không đổi số cũ
public enum LoaiNhatKy
{
    // Thao tác bình thường của thí sinh
    VaoThi = 0,
    MoTrang = 1,
    TraLoi = 2,
    NopBai = 3,
    HetGio = 4,
    KetNoiLai = 5,
    BatCamera = 6,
    DongYCamera = 7,

    // Sự kiện bất thường
    RoiTab = 20,
    RoiCuaSo = 21,
    ThoatToanManHinh = 22,
    KhongToanManHinh = 23,
    SaoChep = 24,
    DoiIp = 25,
    ThietBiKhac = 26,
    MatKetNoi = 27,
    LoiCamera = 28,

    // Xử lý của giám thị hoặc hệ thống
    CanhBao = 40,
    DinhChi = 41,
    ChoThiTiep = 42,
    CongGio = 43
}

// Một dòng trong nhật ký của lượt thi
public class NhatKyThi
{
    [Key]
    public int Id { get; set; }

    public int LanThiId { get; set; }
    [ForeignKey(nameof(LanThiId))]
    public LanThi? LanThi { get; set; }

    public DateTime ThoiGian { get; set; }   // UTC
    public LoaiNhatKy Loai { get; set; }

    [StringLength(500)]
    public string MoTa { get; set; } = string.Empty;

    [StringLength(64)]
    public string? IpAddress { get; set; }

    [StringLength(256)]
    public string? NguoiThucHien { get; set; }   // giám thị; null = thí sinh hoặc hệ thống

    public DateTime? DaXemLuc { get; set; }      // thí sinh bấm đã xem lời nhắc của giám thị (UTC)
}

public enum LyDoChupAnh
{
    VaoThi = 0,
    DinhKy = 1,
    ViPham = 2
}

// Ảnh chụp từ webcam trong lúc thi; file nằm ở App_Data/AnhGiamSat/{LanThiId}
public class AnhGiamSat
{
    [Key]
    public int Id { get; set; }

    public int LanThiId { get; set; }
    [ForeignKey(nameof(LanThiId))]
    public LanThi? LanThi { get; set; }

    public DateTime ThoiGian { get; set; }   // UTC
    public LyDoChupAnh LyDo { get; set; }

    [StringLength(100)]
    public string TenFile { get; set; } = string.Empty;
}

// Trạng thái webcam do trang làm bài báo về (LanThi.TrangThaiCamera)
public static class TrangThaiCamera
{
    public const int ChuaRo = 0;
    public const int DangBat = 1;
    public const int KhongBat = 2;
}

// Các ngưỡng của việc giám sát
public static class QuyTacGiamSat
{
    public const int ChuKyTinHieuGiay = 15;      // trang làm bài gửi tín hiệu mỗi ngần này giây
    public const int MatKetNoiSauGiay = 45;      // im lặng lâu hơn thì coi là mất kết nối

    public const int PhutMoiLanToiDa = 300;      // một lần cộng giờ
    public const int PhutBuThemToiDa = 600;      // tổng giờ bù của một lượt thi
    public const int KyTuCanhBaoToiDa = 300;

    public const int GiaySuKienCachNhau = 10;    // sự kiện cùng loại trong khoảng này chỉ ghi một lần
    public const int SuKienToiDaMoiLoai = 500;   // mỗi lượt thi
    public const int GiayDoiMayCachNhau = 120;   // đổi IP / thiết bị qua lại không ghi dồn dập

    public const int KichThuocAnhToiDa = 200 * 1024;
    public const int AnhCachNhauGiay = 8;
    public const int AnhToiDaMoiLuot = 600;

    public static readonly LoaiNhatKy[] BatThuong =
    {
        LoaiNhatKy.RoiTab, LoaiNhatKy.RoiCuaSo, LoaiNhatKy.ThoatToanManHinh, LoaiNhatKy.KhongToanManHinh,
        LoaiNhatKy.SaoChep, LoaiNhatKy.DoiIp, LoaiNhatKy.ThietBiKhac, LoaiNhatKy.MatKetNoi, LoaiNhatKy.LoiCamera
    };

    public static bool LaBatThuong(LoaiNhatKy loai) => BatThuong.Contains(loai);

    public static string TenLoai(LoaiNhatKy loai) => loai switch
    {
        LoaiNhatKy.VaoThi => "Bắt đầu thi",
        LoaiNhatKy.MoTrang => "Mở trang làm bài",
        LoaiNhatKy.TraLoi => "Trả lời",
        LoaiNhatKy.NopBai => "Nộp bài",
        LoaiNhatKy.HetGio => "Hết giờ",
        LoaiNhatKy.KetNoiLai => "Kết nối lại",
        LoaiNhatKy.BatCamera => "Bật camera",
        LoaiNhatKy.DongYCamera => "Đồng ý chụp ảnh",
        LoaiNhatKy.RoiTab => "Rời tab",
        LoaiNhatKy.RoiCuaSo => "Rời cửa sổ",
        LoaiNhatKy.ThoatToanManHinh => "Thoát toàn màn hình",
        LoaiNhatKy.KhongToanManHinh => "Không toàn màn hình",
        LoaiNhatKy.SaoChep => "Sao chép / dán",
        LoaiNhatKy.DoiIp => "Đổi địa chỉ IP",
        LoaiNhatKy.ThietBiKhac => "Thiết bị khác",
        LoaiNhatKy.MatKetNoi => "Mất kết nối",
        LoaiNhatKy.LoiCamera => "Lỗi camera",
        LoaiNhatKy.CanhBao => "Giám thị nhắc",
        LoaiNhatKy.DinhChi => "Đình chỉ",
        LoaiNhatKy.ChoThiTiep => "Cho thi tiếp",
        LoaiNhatKy.CongGio => "Cộng giờ",
        _ => loai.ToString()
    };
}
