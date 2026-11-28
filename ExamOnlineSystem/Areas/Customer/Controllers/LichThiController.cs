using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Customer.Controllers;

// Lịch thi của sinh viên đang đăng nhập (không nhận id sinh viên từ URL)
[Area("Customer")]
[Authorize(Policy = Quyen.DuThi)]
public class LichThiController : SinhVienControllerBase
{
    private readonly IChamThiService _chamThiService;
    private readonly UserManager<ApplicationUser> _userManager;

    public LichThiController(ISinhVienService sinhVienService, UserManager<ApplicationUser> userManager,
        IChamThiService chamThiService) : base(sinhVienService)
    {
        _chamThiService = chamThiService;
        _userManager = userManager;
    }

    // GET: /Customer/LichThi – lịch thi dạng bảng và dạng lịch tháng (lọc, tìm kiếm phía trình duyệt)
    public async Task<IActionResult> Index()
    {
        var vm = await LayChiTietAsync();
        return vm == null ? KhongCoHoSo() : View(vm);
    }

    // GET: /Customer/LichThi/CoTheThi – kỳ thi sinh viên có tên trong danh sách dự thi và còn tham gia được.
    // Sinh viên không tự đăng ký: danh sách dự thi do phòng đào tạo / giảng viên xếp theo lớp.
    public async Task<IActionResult> CoTheThi()
    {
        var vm = await LayChiTietAsync();
        if (vm == null)
        {
            return KhongCoHoSo();
        }
        var now = DateTime.UtcNow;
        vm.LichThis = vm.LichThis
            .Where(l => !l.DaHuy && now < l.DongLuc && (l.ConDuocThi || l.TrangThai == 1))
            .OrderBy(l => now < l.ThoiGianBatDau) // đang mở lên trước
            .ThenBy(l => l.ThoiGianBatDau)
            .ToList();
        return View(vm);
    }

    // GET: /Customer/LichThi/ChiTiet/5 – chỉ mở được kỳ thi mà sinh viên có tên trong danh sách dự thi
    public async Task<IActionResult> ChiTiet(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return KhongCoHoSo();
        }

        var vm = await SinhVienService.GetKyThiCuaSinhVienAsync(sinhVienId.Value, id.Value);
        if (vm == null)
        {
            return NotFound();
        }
        var (ngayXacNhan, luots) = await _chamThiService.GetPhucKhaoCuaSinhVienAsync(sinhVienId.Value, id.Value);
        ViewData["NgayXacNhan"] = ngayXacNhan;
        ViewData["PhucKhao"] = luots;
        return View(vm);
    }

    // POST: /Customer/LichThi/PhucKhao/5 (id = lịch thi) - gửi phúc khảo cho một lượt thi của chính mình
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PhucKhao(int id, int lanThiId, string? lyDo)
    {
        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return NotFound();
        }
        var (success, message) = await _chamThiService.GuiPhucKhaoAsync(sinhVienId.Value, lanThiId, lyDo);
        TempData[success ? "success" : "error"] = message;
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    // GET: /Customer/LichThi/XacNhan/5 – thông tin kỳ thi, quy định và kiểm tra điều kiện trước khi vào thi
    // (không ghi gì vào CSDL; LamBai/BatDau kiểm tra lại toàn bộ ở máy chủ)
    public async Task<IActionResult> XacNhan(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var sinhVienId = await LaySinhVienIdAsync();
        if (sinhVienId == null)
        {
            return KhongCoHoSo();
        }

        var kyThi = await SinhVienService.GetKyThiCuaSinhVienAsync(sinhVienId.Value, id.Value);
        if (kyThi == null)
        {
            return NotFound(); // không có tên trong danh sách dự thi
        }

        var sinhVien = (await SinhVienService.GetSinhVienByIdAsync(sinhVienId.Value))!;
        var user = await _userManager.GetUserAsync(User);
        return View(new XacNhanVaoThiVM
        {
            KyThi = kyThi,
            SinhVien = sinhVien,
            KiemTras = KiemTraDieuKien(kyThi, user?.DangHoatDong == true, DateTime.UtcNow),
            CoTrangLamBai = true
        });
    }

    private async Task<SinhVienDetailVM?> LayChiTietAsync()
    {
        var sinhVienId = await LaySinhVienIdAsync();
        return sinhVienId == null ? null : await SinhVienService.GetSinhVienDetailAsync(sinhVienId.Value, choSinhVien: true);
    }

    // Các điều kiện vào thi, theo thứ tự hiển thị
    private static List<KiemTraVaoThi> KiemTraDieuKien(KyThiChiTietVM k, bool taiKhoanHoatDong, DateTime now)
    {
        var ds = new List<KiemTraVaoThi>
        {
            new() { Ten = "Có tên trong danh sách dự thi", MoTa = "Bạn được xếp vào kỳ thi này.", MucDo = MucDoKiemTra.Dat },
            taiKhoanHoatDong
                ? new() { Ten = "Tài khoản đang hoạt động", MoTa = "Tài khoản không bị khóa.", MucDo = MucDoKiemTra.Dat }
                : new() { Ten = "Tài khoản đang hoạt động", MoTa = "Tài khoản của bạn đang bị khóa. Vui lòng liên hệ phòng đào tạo.", MucDo = MucDoKiemTra.KhongDat }
        };

        var bd = k.ThoiGianBatDau.ToLocalTime();
        var kt = k.ThoiGianKetThuc.ToLocalTime();
        if (now < k.ThoiGianBatDau)
        {
            ds.Add(new() { Ten = "Trong giờ thi", MoTa = $"Chưa đến giờ thi. Bài thi mở lúc {bd:HH:mm dd/MM/yyyy}.", MucDo = MucDoKiemTra.KhongDat });
        }
        else if (k.HanLuotDangLam is { } han && now < han && now >= k.ThoiGianKetThuc)
        {
            // Lượt đang làm dở được giám thị cộng giờ: vẫn vào lại được sau giờ đóng
            ds.Add(new() { Ten = "Trong giờ thi", MoTa = $"Bạn được cộng giờ, phải nộp trước {han.ToLocalTime():HH:mm}.", MucDo = MucDoKiemTra.CanhBao });
        }
        else if (now >= k.ThoiGianKetThuc)
        {
            ds.Add(new() { Ten = "Trong giờ thi", MoTa = $"Kỳ thi đã kết thúc lúc {kt:HH:mm dd/MM/yyyy}.", MucDo = MucDoKiemTra.KhongDat });
        }
        else
        {
            ds.Add(new() { Ten = "Trong giờ thi", MoTa = $"Bài thi đang mở, đóng lúc {kt:HH:mm}.", MucDo = MucDoKiemTra.Dat });

            // Còn ít thời gian hơn thời lượng làm bài: vẫn vào được nhưng phải nộp trước giờ đóng
            // (đã nộp bài thì không cần kiểm tra mục này)
            var conLai = (int)Math.Floor((k.ThoiGianKetThuc - now).TotalMinutes);
            if (k.ConDuocThi)
            {
                ds.Add(conLai >= k.ThoiLuong
                    ? new() { Ten = "Đủ thời gian làm bài", MoTa = $"Còn {conLai} phút đến giờ đóng, đủ cho {k.ThoiLuong} phút làm bài.", MucDo = MucDoKiemTra.Dat }
                    : new() { Ten = "Đủ thời gian làm bài", MoTa = $"Chỉ còn {conLai} phút đến giờ đóng, ít hơn {k.ThoiLuong} phút làm bài. Bạn phải nộp trước {kt:HH:mm}.", MucDo = MucDoKiemTra.CanhBao });
            }
        }

        ds.Add(k.TrangThai switch
        {
            2 when k.BiDinhChi => new() { Ten = "Không vi phạm quy chế", MoTa = $"Bạn đã bị đình chỉ thi. {k.LyDoDinhChi}", MucDo = MucDoKiemTra.KhongDat },
            2 when k.ConDuocThi => new() { Ten = "Còn lượt thi", MoTa = $"Bạn đã nộp bài, còn {k.SoLuotConLai} lượt thi. Điểm cao nhất được tính.", MucDo = MucDoKiemTra.CanhBao },
            2 when k.SoLanThiToiDa > 1 => new() { Ten = "Còn lượt thi", MoTa = $"Bạn đã dùng hết {k.SoLanThiToiDa} lượt thi.", MucDo = MucDoKiemTra.KhongDat },
            2 => new() { Ten = "Chưa nộp bài", MoTa = "Bạn đã nộp bài cho kỳ thi này.", MucDo = MucDoKiemTra.KhongDat },
            1 => new() { Ten = "Chưa nộp bài", MoTa = "Bạn đang có bài làm dở; vào thi sẽ tiếp tục bài đó.", MucDo = MucDoKiemTra.CanhBao },
            _ => new() { Ten = "Chưa nộp bài", MoTa = "Bạn chưa làm bài kỳ thi này.", MucDo = MucDoKiemTra.Dat }
        });

        if (k.DaHuy)
        {
            ds.Add(new() { Ten = "Lịch thi còn hiệu lực", MoTa = $"Lịch thi đã bị hủy: {k.LyDoHuy}", MucDo = MucDoKiemTra.KhongDat });
        }

        ds.Add(k.DaPhatHanh && k.SoCauHoi > 0
            ? new() { Ten = "Đề thi sẵn sàng", MoTa = $"Đề đã phát hành, gồm {k.SoCauHoi} câu.", MucDo = MucDoKiemTra.Dat }
            : new() { Ten = "Đề thi sẵn sàng", MoTa = "Đề thi chưa được phát hành hoặc chưa có câu hỏi. Vui lòng báo giảng viên.", MucDo = MucDoKiemTra.KhongDat });

        return ds;
    }
}
