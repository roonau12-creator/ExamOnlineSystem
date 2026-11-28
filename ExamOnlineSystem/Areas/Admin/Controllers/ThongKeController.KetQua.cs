using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

// Thống kê kết quả thi theo khoa, môn học, kỳ thi
public partial class ThongKeController
{
    // GET: /Admin/ThongKe/KetQua?KhoaId=&MonHocId=&KyThiId=&TuNgay=&DenNgay=&PhamVi=xacnhan|tatca
    public async Task<IActionResult> KetQua(BoLocThongKeKetQua loc) => View(await LayThongKeKetQuaAsync(loc));

    public async Task<IActionResult> KetQuaExcel(BoLocThongKeKetQua loc) =>
        File(BaoCaoBang.Excel(BaoCaoThongKe.KetQua(await LayThongKeKetQuaAsync(loc))), BaoCaoBang.LoaiExcel,
            $"ThongKeKetQua_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");

    public async Task<IActionResult> KetQuaPdf(BoLocThongKeKetQua loc) =>
        File(BaoCaoBang.Pdf(BaoCaoThongKe.KetQua(await LayThongKeKetQuaAsync(loc))), BaoCaoBang.LoaiPdf,
            $"ThongKeKetQua_{DateTime.Now:yyyyMMdd_HHmm}.pdf");

    private Task<ThongKeKetQuaVM> LayThongKeKetQuaAsync(BoLocThongKeKetQua loc)
    {
        // Giá trị lạ coi như mặc định
        if (loc.PhamVi != BoLocThongKeKetQua.MoiDiem)
        {
            loc.PhamVi = BoLocThongKeKetQua.DaXacNhan;
        }
        return _thongKeService.GetThongKeKetQuaAsync(loc);
    }
}
