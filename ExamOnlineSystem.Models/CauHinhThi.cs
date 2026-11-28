using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models;

// Cấu hình chấm điểm và quy tắc thi, dùng chung cho Kỳ thi và Lịch thi (ca thi).
// Không phải bảng riêng: EF đưa các cột này vào từng bảng.
public abstract class CauHinhThi
{
    // Để trống (null) = lấy theo đề thi
    public int? ThoiLuongRieng { get; set; }          // phút làm bài
    public int? SoCauRieng { get; set; }              // mỗi lượt thi rút ngẫu nhiên ngần này câu từ đề
    public double? TongDiemRieng { get; set; }        // điểm từng câu được quy đổi theo tỷ lệ

    public double DiemDat { get; set; } = 5;          // điểm đạt, thang 10
    public int SoLanThiToiDa { get; set; } = 1;       // nhiều lượt thì lấy điểm cao nhất
    public bool TronCauHoi { get; set; }              // mỗi lượt thi một thứ tự câu riêng
    public bool TronDapAn { get; set; }               // mỗi lượt thi một thứ tự đáp án riêng (câu trắc nghiệm)
    public bool KiemTraRoiTab { get; set; } = true;   // theo dõi việc mở / chuyển tab khác
    public int SoLanCanhBaoRoiTab { get; set; }       // số lần được nhắc trước khi đình chỉ (0 = đình chỉ ngay)
    public bool ChanSaoChep { get; set; }             // chặn sao chép, dán, chuột phải trên trang làm bài
    public bool TinhDiemTungPhan { get; set; }        // câu nhiều đáp án đúng: cho điểm theo số ý đúng
    public bool YeuCauToanManHinh { get; set; }       // yêu cầu làm bài toàn màn hình, thoát ra thì ghi nhận
    public bool GiamSatWebcam { get; set; }           // chụp ảnh webcam trong lúc thi, thí sinh phải đồng ý
    public int PhutChupAnh { get; set; } = 3;         // chụp định kỳ mỗi ngần này phút
    [StringLength(4000)]
    public string? NoiQuy { get; set; }               // nội quy riêng, thí sinh phải đồng ý trước khi vào thi

    public void ChepQuyTacTu(CauHinhThi nguon)
    {
        ThoiLuongRieng = nguon.ThoiLuongRieng;
        SoCauRieng = nguon.SoCauRieng;
        TongDiemRieng = nguon.TongDiemRieng;
        DiemDat = nguon.DiemDat;
        SoLanThiToiDa = nguon.SoLanThiToiDa;
        TronCauHoi = nguon.TronCauHoi;
        TronDapAn = nguon.TronDapAn;
        KiemTraRoiTab = nguon.KiemTraRoiTab;
        SoLanCanhBaoRoiTab = nguon.SoLanCanhBaoRoiTab;
        ChanSaoChep = nguon.ChanSaoChep;
        TinhDiemTungPhan = nguon.TinhDiemTungPhan;
        YeuCauToanManHinh = nguon.YeuCauToanManHinh;
        GiamSatWebcam = nguon.GiamSatWebcam;
        PhutChupAnh = nguon.PhutChupAnh;
        NoiQuy = nguon.NoiQuy;
    }
}
