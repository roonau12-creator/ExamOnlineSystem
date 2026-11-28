using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Customer.Controllers;

// Sinh viên xem, tra cứu và tải kết quả thi của chính mình (lấy theo tài khoản đang đăng nhập)
[Area("Customer")]
[Authorize(Policy = Quyen.DuThi)]
public class KetQuaThiController : SinhVienControllerBase
{
    private readonly IKetQuaThiService _ketQuaThiService;

    public KetQuaThiController(ISinhVienService sinhVienService, IKetQuaThiService ketQuaThiService) : base(sinhVienService)
    {
        _ketQuaThiService = ketQuaThiService;
    }

    // GET: /Customer/KetQuaThi?MonHocId=&KetQua=&TuNgay=&DenNgay=
    public async Task<IActionResult> Index(BoLocKetQua loc)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        var vm = sinhVienId == null
            ? null
            : await SinhVienService.GetSinhVienDetailAsync(sinhVienId.Value, choSinhVien: true);
        if (vm == null)
        {
            return KhongCoHoSo();
        }

        ViewData["Loc"] = loc;
        ViewData["MonHocs"] = vm.LichThis
            .Select(l => (Id: l.MonHocId, Ten: l.TenMonHoc))
            .Distinct()
            .OrderBy(m => m.Ten)
            .ToList();

        // Số câu đúng / sai chỉ cho lượt thi đã công bố
        var daCongBo = vm.LichThis.Where(l => l.DaCongBo && !l.DaHuy).Select(l => l.LichThiId).ToHashSet();
        ViewData["ThongKe"] = await _ketQuaThiService.GetThongKeCauAsync(
            vm.LanThis.Where(l => l.TrangThai != 0 && daCongBo.Contains(l.LichThiId)).Select(l => l.Id));

        // Lọc cùng điều kiện với file xuất; ngày so theo giờ địa phương
        vm.LichThis = vm.LichThis.Where(l =>
                (loc.MonHocId == null || l.MonHocId == loc.MonHocId) &&
                (loc.TuNgay == null || DateTime.SpecifyKind(l.ThoiGianBatDau, DateTimeKind.Utc).ToLocalTime().Date >= loc.TuNgay.Value.Date) &&
                (loc.DenNgay == null || DateTime.SpecifyKind(l.ThoiGianBatDau, DateTimeKind.Utc).ToLocalTime().Date <= loc.DenNgay.Value.Date) &&
                loc.KetQua switch
                {
                    BoLocKetQua.Dat => l.DiemHe10 >= l.DiemDat,
                    BoLocKetQua.KhongDat => l.DiemHe10 < l.DiemDat,
                    BoLocKetQua.ChuaCoDiem => l.Diem == null,
                    _ => true
                })
            .ToList();
        var conLai = vm.LichThis.Select(l => l.LichThiId).ToHashSet();
        vm.LanThis = vm.LanThis.Where(l => conLai.Contains(l.LichThiId)).ToList();
        return View(vm);
    }

    // GET: /Customer/KetQuaThi/Bai/7 (id = Id lượt thi) - kết quả chi tiết của lượt thi của mình, sau khi công bố.
    // Không bao giờ có đáp án đúng: chỉ lựa chọn của sinh viên, điểm từng câu và nhận xét của người chấm.
    public async Task<IActionResult> Bai(int id)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        var vm = sinhVienId == null ? null : await _ketQuaThiService.GetBaiCuaSinhVienAsync(sinhVienId.Value, id);
        if (vm == null)
        {
            return NotFound();
        }

        // Thông tin kỳ thi (đề, thời lượng, giảng viên) cho thẻ kết quả
        ViewData["KyThi"] = await SinhVienService.GetKyThiCuaSinhVienAsync(sinhVienId!.Value, vm.LichThiId);
        return View(vm);
    }

    // Trang cũ: đã chuyển sang mục Phúc khảo riêng
    public IActionResult PhucKhao() => RedirectToAction("Index", "PhucKhao");

    public Task<IActionResult> XuatExcel(BoLocKetQua loc) => XuatAsync(loc, pdf: false, chiLich: null);

    public Task<IActionResult> XuatPdf(BoLocKetQua loc) => XuatAsync(loc, pdf: true, chiLich: null);

    // GET: /Customer/KetQuaThi/XuatPdfLich/5 (id = lịch thi) – phiếu kết quả PDF của một kỳ thi
    public Task<IActionResult> XuatPdfLich(int id) => XuatAsync(new BoLocKetQua(), pdf: true, chiLich: new HashSet<int> { id });

    private async Task<IActionResult> XuatAsync(BoLocKetQua loc, bool pdf, HashSet<int>? chiLich)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        var sinhVien = sinhVienId == null ? null : await SinhVienService.GetSinhVienByIdAsync(sinhVienId.Value);
        if (sinhVien == null)
        {
            return NotFound();
        }
        // Chỉ nhận các điều kiện của trang sinh viên; người xem luôn là chính mình, chỉ kết quả đã công bố
        var (dong, _) = await _ketQuaThiService.TraCuuAsync(new BoLocKetQua
            {
                MonHocId = loc.MonHocId,
                KetQua = loc.KetQua,
                TuNgay = loc.TuNgay,
                DenNgay = loc.DenNgay
            },
            chiLich, sinhVien.Id, chiDaCongBo: true);
        if (chiLich != null && dong.Count == 0)
        {
            return NotFound(); // kỳ thi không phải của mình hoặc chưa công bố
        }
        var bc = BaoCaoKetQua.CaNhan(dong, sinhVien.MaSinhVien, sinhVien.HoTen, sinhVien.Lop?.MaLop ?? "—");
        var ten = $"{(chiLich != null ? "KetQua" : "BangDiem")}_{string.Concat(sinhVien.MaSinhVien.Split(Path.GetInvalidFileNameChars()))}" +
                  (chiLich != null ? $"_LT{chiLich.First():0000}" : "");
        return pdf
            ? File(bc.Pdf(), BaoCaoBang.LoaiPdf, ten + ".pdf")
            : File(bc.Excel(), BaoCaoBang.LoaiExcel, ten + ".xlsx");
    }
}
