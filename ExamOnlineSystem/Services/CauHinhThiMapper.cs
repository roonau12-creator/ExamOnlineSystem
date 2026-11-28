using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Services;

// Chuyển cấu hình thi giữa form và bản ghi (Kỳ thi hoặc Lịch thi)
public static class CauHinhThiMapper
{
    public static void GanVao(this CauHinhThiFormVM vm, CauHinhThi dich)
    {
        dich.ThoiLuongRieng = vm.ThoiLuongRieng;
        dich.SoCauRieng = vm.SoCauRieng;
        dich.TongDiemRieng = vm.TongDiemRieng == null ? null : Math.Round(vm.TongDiemRieng.Value, 2);
        dich.DiemDat = Math.Round(vm.DiemDat, 2);
        dich.SoLanThiToiDa = vm.SoLanThiToiDa;
        dich.TronCauHoi = vm.TronCauHoi;
        dich.TronDapAn = vm.TronDapAn;
        dich.KiemTraRoiTab = vm.KiemTraRoiTab;
        dich.SoLanCanhBaoRoiTab = vm.KiemTraRoiTab ? vm.SoLanCanhBaoRoiTab : 0;
        dich.ChanSaoChep = vm.ChanSaoChep;
        dich.TinhDiemTungPhan = vm.TinhDiemTungPhan;
        dich.YeuCauToanManHinh = vm.YeuCauToanManHinh;
        dich.GiamSatWebcam = vm.GiamSatWebcam;
        dich.PhutChupAnh = vm.PhutChupAnh;
        dich.NoiQuy = string.IsNullOrWhiteSpace(vm.NoiQuy) ? null : vm.NoiQuy.Trim();
    }

    public static void NapTu(this CauHinhThiFormVM vm, CauHinhThi nguon)
    {
        vm.ThoiLuongRieng = nguon.ThoiLuongRieng;
        vm.SoCauRieng = nguon.SoCauRieng;
        vm.TongDiemRieng = nguon.TongDiemRieng;
        vm.DiemDat = nguon.DiemDat;
        vm.SoLanThiToiDa = nguon.SoLanThiToiDa;
        vm.TronCauHoi = nguon.TronCauHoi;
        vm.TronDapAn = nguon.TronDapAn;
        vm.KiemTraRoiTab = nguon.KiemTraRoiTab;
        vm.SoLanCanhBaoRoiTab = nguon.SoLanCanhBaoRoiTab;
        vm.ChanSaoChep = nguon.ChanSaoChep;
        vm.TinhDiemTungPhan = nguon.TinhDiemTungPhan;
        vm.YeuCauToanManHinh = nguon.YeuCauToanManHinh;
        vm.GiamSatWebcam = nguon.GiamSatWebcam;
        vm.PhutChupAnh = nguon.PhutChupAnh;
        vm.NoiQuy = nguon.NoiQuy;
    }

    // Tên các ô cấu hình, để bỏ lỗi kiểm tra khi giá trị được lấy từ nơi khác thay vì từ form
    public static readonly string[] TenTruong = typeof(CauHinhThiFormVM).GetProperties().Select(p => p.Name).ToArray();
}
