using ExamOnlineSystem.Areas.Admin.Models;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Services;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ExamOnlineSystem.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Quyen.LichThiXem)]
public partial class LichThiController : Controller
{
    // Cho phép bắt đầu lệch về quá khứ tối đa 5 phút (thời gian điền form)
    private static readonly TimeSpan DungSaiQuaKhu = TimeSpan.FromMinutes(5);

    private readonly ILichThiService _lichThiService;
    private readonly IDeThiService _deThiService;
    private readonly ICauHoiService _cauHoiService;
    private readonly ILopService _lopService;
    private readonly IKyThiService _kyThiService;
    private readonly IDanhMucThiService _danhMucThiService;
    private readonly IChamThiService _chamThiService;
    private readonly UserManager<ApplicationUser> _userManager;

    public LichThiController(ILichThiService lichThiService, IDeThiService deThiService,
        ICauHoiService cauHoiService, ILopService lopService, UserManager<ApplicationUser> userManager,
        IKyThiService kyThiService, IDanhMucThiService danhMucThiService, IChamThiService chamThiService)
    {
        _chamThiService = chamThiService;
        _danhMucThiService = danhMucThiService;
        _kyThiService = kyThiService;
        _lichThiService = lichThiService;
        _deThiService = deThiService;
        _cauHoiService = cauHoiService;
        _lopService = lopService;
        _userManager = userManager;
    }

    // GET: /Admin/LichThi
    public IActionResult Index()
    {
        return View();
    }

    // GET: /Admin/LichThi/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }
        var lt = await _lichThiService.GetLichThiByIdAsync(id.Value);
        if (lt == null)
        {
            return NotFound();
        }
        if (!await _lichThiService.DuocXemLichThiAsync(User, lt.Id))
        {
            return Forbid();
        }

        var bayGio = DateTime.UtcNow;
        var trangThai = TrangThaiCua(lt);
        // Bản ghi danh sách đã có sẵn tên môn, tên giảng viên (không phụ thuộc Include của GetLichThiByIdAsync)
        var item = (await _lichThiService.GetAllLichThiAsync()).FirstOrDefault(x => x.Id == lt.Id);

        // Quyền thao tác: Admin / cán bộ quản lý thi hoặc giảng viên phụ trách
        var laNguoiPhuTrach = await LaNguoiPhuTrachAsync(lt);
        var chuaKetThuc = trangThai != TrangThaiLichThi.DaKetThuc && trangThai != TrangThaiLichThi.DaHuy;
        var daCoNguoiThi = await _lichThiService.DaCoNguoiThiAsync(lt.Id);

        // Lớp tham gia (kèm khoa, sĩ số) và danh sách sinh viên dự thi
        var lopIds = lt.LichThiLops.Select(x => x.LopId).ToHashSet();
        var cacLop = (await _lichThiService.GetLopChoLichThiAsync())
            .Where(l => lopIds.Contains(l.Id))
            .OrderBy(l => l.MaLop)
            .Select(l => new LopDuThiVM
            {
                Id = l.Id,
                MaLop = l.MaLop,
                TenLop = l.TenLop,
                TenKhoa = l.TenKhoa,
                SoSinhVien = l.SoSinhVien
            })
            .ToList();

        var dsDuThi = await _lichThiService.GetSinhVienDuThiByLichThiAsync(lt.Id);
        var sinhViens = dsDuThi
            .Where(x => x.SinhVien != null)
            .Select(x =>
            {
                var sv = x.SinhVien!;
                return new SinhVienDuThiVM
                {
                    Id = x.Id,
                    SoBaoDanh = x.SoBaoDanh,
                    PhongThiId = x.PhongThiId,
                    MaPhong = x.PhongThi?.MaPhong,
                    ThemThuCong = x.ThemThuCong,
                    MaSinhVien = sv.MaSinhVien,
                    HoTen = sv.HoTen,
                    NgaySinh = sv.NgaySinh,
                    GioiTinh = sv.GioiTinh,
                    MaLop = sv.Lop?.MaLop ?? string.Empty,
                    TenLop = sv.Lop?.TenLop ?? string.Empty,
                    Email = sv.Email,
                    SoDienThoai = sv.SoDienThoai,
                    TrangThai = x.TrangThai,
                    ThoiGianBatDau = x.ThoiGianBatDau,
                    ThoiGianNopBai = x.ThoiGianNopBai,
                    Diem = x.Diem
                };
            })
            .ToList();

        var vm = new LichThiChiTietVM
        {
            LichThi = lt,
            TenMonHoc = item?.TenMonHoc ?? lt.DeThi?.MonHoc?.TenMonHoc ?? string.Empty,
            TenGiaoVien = item?.TenGiaoVien ?? lt.GiaoVien?.HoTen ?? string.Empty,
            TrangThai = trangThai,
            ConLaiPhut = (int)Math.Ceiling(((bayGio < lt.ThoiGianBatDau ? lt.ThoiGianBatDau : lt.ThoiGianKetThuc) - bayGio).TotalMinutes),
            SuaDuoc = laNguoiPhuTrach && chuaKetThuc,
            XoaDuoc = laNguoiPhuTrach && XoaDuoc(trangThai),
            CongBoDuoc = laNguoiPhuTrach && trangThai == TrangThaiLichThi.Nhap,
            VeNhapDuoc = laNguoiPhuTrach && trangThai == TrangThaiLichThi.SapDienRa && !daCoNguoiThi,
            HuyDuoc = laNguoiPhuTrach && !daCoNguoiThi &&
                      (trangThai == TrangThaiLichThi.SapDienRa || trangThai == TrangThaiLichThi.DangDienRa),
            KhoiPhucDuoc = laNguoiPhuTrach && trangThai == TrangThaiLichThi.DaHuy,
            ChiaPhongDuoc = laNguoiPhuTrach && chuaKetThuc && !daCoNguoiThi,
            Phongs = await _lichThiService.PhongCuaLichAsync(lt.Id),
            BiLoais = await _lichThiService.GetBiLoaiAsync(lt.Id),
            GiamKhaos = await _chamThiService.GetGiamKhaoAsync(lt.Id),
            // Chấm bài thường phân công sau giờ thi nên lịch đã kết thúc vẫn đổi được giám khảo
            PhanCongGiamKhaoDuoc = laNguoiPhuTrach && trangThai != TrangThaiLichThi.DaHuy,
            UngVienGiamKhaos = laNguoiPhuTrach && trangThai != TrangThaiLichThi.DaHuy
                ? await _chamThiService.GetUngVienGiamKhaoAsync()
                : new List<GiamThiVM>(),
            Lops = cacLop,
            GiamThis = await _lichThiService.GetGiamThiAsync(lt.Id),
            UngVienGiamThis = laNguoiPhuTrach && chuaKetThuc
                ? await _lichThiService.GetUngVienGiamThiAsync()
                : new List<GiamThiVM>(),
            SinhViens = sinhViens.OrderBy(s => s.SoBaoDanh ?? int.MaxValue).ThenBy(s => s.MaLop).ThenBy(s => s.MaSinhVien).ToList()
        };
        return View(vm);
    }

    // GET: /Admin/LichThi/Create?deThiId=5 (deThiId không bắt buộc: chọn sẵn đề)
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> Create(int? deThiId, int? kyThiId)
    {
        var vm = new LichThiFormVM();
        var cacDe = await DeDuocChonAsync();
        if (kyThiId != null)
        {
            var (kyThi, loiKyThi) = await KyThiDuocThemCaAsync(kyThiId.Value);
            if (kyThi == null)
            {
                TempData["error"] = loiKyThi;
                return RedirectToAction("Index", "KyThi");
            }
            vm.KyThiId = kyThi.Id;
            vm.NapTu(kyThi);
            vm.TenLichThi = $"{kyThi.TenKyThi} – Ca {await _kyThiService.DemCaThiAsync(kyThi.Id) + 1}";
            cacDe = cacDe.Where(d => d.MonHocId == kyThi.MonHocId).ToList();
            ViewData["KyThi"] = kyThi;
        }
        var de = cacDe.FirstOrDefault(d => d.Id == deThiId);
        if (de != null)
        {
            vm.DeThiId = de.Id;
            if (vm.KyThiId == null)
            {
                vm.TenLichThi = de.TenDeThi;
            }
        }
        await NapDuLieuForm(cacDe);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> Create(LichThiFormVM vm)
    {
        var cacDe = await DeDuocChonAsync();
        var cacLop = await _lichThiService.GetLopChoLichThiAsync();
        // Ca của kỳ thi: quy tắc lấy từ kỳ thi (không tin giá trị gửi lên), đề phải đúng môn
        if (vm.KyThiId != null)
        {
            var (kyThi, loiKyThi) = await KyThiDuocThemCaAsync(vm.KyThiId.Value);
            if (kyThi == null)
            {
                TempData["error"] = loiKyThi;
                return RedirectToAction("Index", "KyThi");
            }
            LayQuyTac(vm, kyThi);
            cacDe = cacDe.Where(d => d.MonHocId == kyThi.MonHocId).ToList();
            ViewData["KyThi"] = kyThi;
        }
        var (de, batDau, ketThuc) = await ValidateAsync(vm, cacDe, cacLop, boQuaId: null);

        if (!ModelState.IsValid)
        {
            await NapDuLieuForm(cacDe, cacLop);
            return View(vm);
        }

        // Giảng viên phụ trách: tài khoản giảng viên => chính họ; Admin => giảng viên tạo đề
        var gv = await GiaoVienHienTaiAsync();
        var lichThi = await _lichThiService.CreateLichThiAsync(new LichThi(CauHinhTuForm(vm))
        {
            KyThiId = vm.KyThiId,
            TenLichThi = vm.TenLichThi,
            DeThiId = de!.Id,
            ThoiGianBatDau = batDau!.Value,
            ThoiGianKetThuc = ketThuc!.Value,
            CaThiId = await CaThiKhopAsync(vm.CaThiId, batDau.Value, ketThuc.Value),
            TinhTrang = vm.LuuNhap ? TinhTrangLichThi.Nhap : TinhTrangLichThi.CongBo,
            GiaoVienId = gv?.Id ?? de.GiaoVienId,
            GhiChu = vm.GhiChu?.Trim() ?? string.Empty,
            NgayTao = DateTime.UtcNow
        }, vm.LopIds, vm.PhongIds);

        var soSv = cacLop.Where(l => vm.LopIds.Contains(l.Id)).Sum(l => l.SoSinhVien);
        TempData["success"] = $"Đã tạo lịch thi \"{lichThi.TenLichThi}\" ({batDau.Value.ToLocalTime():dd/MM/yyyy HH:mm}) " +
                              $"cho {vm.LopIds.Count} lớp, {soSv} sinh viên" +
                              (vm.LuuNhap ? ". Lịch đang là bản nháp: sinh viên chỉ thấy sau khi công bố" : "");
        return vm.KyThiId != null
            ? RedirectToAction("Details", "KyThi", new { id = vm.KyThiId })
            : RedirectToAction("Index");
    }

    // GET: /Admin/LichThi/Edit/5
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }
        var lt = await _lichThiService.GetLichThiByIdAsync(id.Value);
        if (lt == null)
        {
            return NotFound();
        }
        if (await LoiKhongSuaDuocAsync(lt) is { } loi)
        {
            TempData["error"] = loi;
            return RedirectToAction("Index");
        }

        var vm = new LichThiFormVM
        {
            Id = lt.Id,
            TenLichThi = lt.TenLichThi,
            DeThiId = lt.DeThiId,
            ThoiGianBatDau = lt.ThoiGianBatDau.ToLocalTime(),
            ThoiGianKetThuc = lt.ThoiGianKetThuc.ToLocalTime(),
            LopIds = lt.LichThiLops.Select(x => x.LopId).ToList(),
            PhongIds = lt.PhongLichThis.Select(x => x.PhongThiId).ToList(),
            CaThiId = lt.CaThiId,
            GhiChu = lt.GhiChu
        };
        NapCauHinhVaoForm(vm, lt);
        vm.KyThiId = lt.KyThiId;
        var cacDeSua = await DeDuocChonAsync(lt.DeThiId);
        if (lt.KyThiId != null && await _kyThiService.GetByIdAsync(lt.KyThiId.Value) is { } kyThiCuaCa)
        {
            cacDeSua = cacDeSua.Where(d => d.MonHocId == kyThiCuaCa.MonHocId).ToList();
            ViewData["KyThi"] = kyThiCuaCa;
        }
        await NapDuLieuForm(cacDeSua);
        ViewData["TrangThai"] = TrangThaiCua(lt);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> Edit(int id, LichThiFormVM vm)
    {
        if (id != vm.Id)
        {
            return NotFound();
        }
        var lt = await _lichThiService.GetLichThiByIdAsync(id);
        if (lt == null)
        {
            return NotFound();
        }
        if (await LoiKhongSuaDuocAsync(lt) is { } loi)
        {
            TempData["error"] = loi;
            return RedirectToAction("Index");
        }

        var trangThai = TrangThaiCua(lt);
        var cacDe = await DeDuocChonAsync(lt.DeThiId);
        var cacLop = await _lichThiService.GetLopChoLichThiAsync();
        DeThiListItemVM? de;
        DateTime? batDau, ketThuc;

        // Ca của kỳ thi giữ quy tắc đang có (đổi tại trang Kỳ thi); chỉ mật khẩu đặt riêng
        vm.KyThiId = lt.KyThiId;
        if (lt.KyThiId != null && await _kyThiService.GetByIdAsync(lt.KyThiId.Value) is { } kyThiCuaCa)
        {
            LayQuyTac(vm, lt);
            cacDe = cacDe.Where(d => d.MonHocId == kyThiCuaCa.MonHocId).ToList();
            ViewData["KyThi"] = kyThiCuaCa;
        }

        if (trangThai == TrangThaiLichThi.DangDienRa)
        {
            // Đang diễn ra: đề, giờ bắt đầu, lớp giữ nguyên theo DB (ô trên form bị khóa nên không gửi lên)
            vm.DeThiId = lt.DeThiId;
            vm.ThoiGianBatDau = lt.ThoiGianBatDau.ToLocalTime();
            vm.LopIds = lt.LichThiLops.Select(x => x.LopId).ToList();
            vm.PhongIds = lt.PhongLichThis.Select(x => x.PhongThiId).ToList();
            ModelState.Remove(nameof(vm.DeThiId));
            ModelState.Remove(nameof(vm.ThoiGianBatDau));
            ModelState.Remove(nameof(vm.LopIds));
            // Quy tắc thi cũng giữ nguyên khi đang thi (chỉ đổi được mật khẩu, phòng khi bị lộ)
            var matKhauMoi = vm.MatKhauThi;
            LayQuyTac(vm, lt);
            vm.MatKhauThi = matKhauMoi;
            (de, batDau, ketThuc) = await ValidateDangDienRaAsync(vm, lt, cacDe);
        }
        else
        {
            (de, batDau, ketThuc) = await ValidateAsync(vm, cacDe, cacLop, boQuaId: id,
                phongCu: lt.PhongLichThis.Select(x => x.PhongThiId).ToHashSet());
        }

        if (!ModelState.IsValid)
        {
            await NapDuLieuForm(cacDe, cacLop);
            ViewData["TrangThai"] = trangThai;
            return View(vm);
        }

        await _lichThiService.UpdateLichThiAsync(new LichThi(CauHinhTuForm(vm))
        {
            Id = id,
            TenLichThi = vm.TenLichThi,
            DeThiId = de!.Id,
            ThoiGianBatDau = batDau!.Value,
            ThoiGianKetThuc = ketThuc!.Value,
            CaThiId = await CaThiKhopAsync(vm.CaThiId, batDau.Value, ketThuc.Value),
            GhiChu = vm.GhiChu?.Trim() ?? string.Empty
        }, vm.LopIds, vm.PhongIds);

        var thayDoi = new List<string>();
        if (lt.DeThiId != de.Id) thayDoi.Add($"đề {lt.DeThi?.MaDeThi} → {de.MaDeThi}");
        if (lt.ThoiGianBatDau != batDau) thayDoi.Add($"bắt đầu {lt.ThoiGianBatDau.ToLocalTime():dd/MM HH:mm} → {batDau.Value.ToLocalTime():dd/MM HH:mm}");
        if (lt.ThoiGianKetThuc != ketThuc) thayDoi.Add($"kết thúc {lt.ThoiGianKetThuc.ToLocalTime():dd/MM HH:mm} → {ketThuc.Value.ToLocalTime():dd/MM HH:mm}");
        var lopCu = lt.LichThiLops.Select(x => x.LopId).ToHashSet();
        if (!lopCu.SetEquals(vm.LopIds)) thayDoi.Add($"lớp: {lopCu.Count} → {vm.LopIds.Count} lớp");
        if (!lt.PhongLichThis.Select(x => x.PhongThiId).ToHashSet().SetEquals(vm.PhongIds)) thayDoi.Add("phòng thi");
        if (lt.TenLichThi != vm.TenLichThi) thayDoi.Add("tên");
        if (lt.GhiChu != (vm.GhiChu?.Trim() ?? "")) thayDoi.Add("ghi chú");
        if (KhacCauHinh(lt, CauHinhTuForm(vm))) thayDoi.Add("quy tắc thi");
        TempData["success"] = $"Đã cập nhật lịch thi \"{vm.TenLichThi}\"" +
                              (thayDoi.Count > 0 ? $": {string.Join(", ", thayDoi)}" : " (không có thay đổi)");
        return RedirectToAction("Index");
    }

    // POST: /Admin/LichThi/PhanCongGiamThi/5 - thay danh sách giám thị của lịch thi
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> PhanCongGiamThi(int id, List<string> userIds, Dictionary<string, int?>? phong)
    {
        var lt = await _lichThiService.GetLichThiByIdAsync(id);
        if (lt == null)
        {
            return NotFound();
        }
        if (await LoiKhongSuaDuocAsync(lt) is { } loi)
        {
            TempData["error"] = loi;
        }
        else if (await _lichThiService.LuuGiamThiAsync(id, userIds
                     .Where(u => !string.IsNullOrWhiteSpace(u))
                     .Distinct()
                     .ToDictionary(u => u, u => phong?.GetValueOrDefault(u))) is { } loiLuu)
        {
            TempData["error"] = loiLuu;
        }
        else
        {
            TempData["success"] = "Đã lưu danh sách giám thị";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Admin/LichThi/PhanCongGiamKhao/5 - thay danh sách giám khảo của lịch thi
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public Task<IActionResult> PhanCongGiamKhao(int id, List<string> userIds) => ThaoTacAsync(id, async lt =>
    {
        if (lt.TinhTrang == TinhTrangLichThi.DaHuy)
        {
            return (false, "Lịch thi đã hủy");
        }
        return await _chamThiService.LuuGiamKhaoAsync(id, userIds)
            ? (true, "Đã lưu danh sách giám khảo")
            : (false, "Có tài khoản không còn vai trò Giám khảo hoặc đã bị khóa. Vui lòng chọn lại.");
    });

    // ===== Kiểm tra dữ liệu =====

    // POST: /Admin/LichThi/ThietLapThoiGian - đặt ngày giờ bắt đầu / kết thúc từ trang Chi tiết (AJAX).
    // batDau, ketThuc dạng "dd/MM/yyyy HH:mm" (giờ địa phương). Lịch đang diễn ra: chỉ đổi giờ kết thúc.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> ThietLapThoiGian(int id, string? batDau, string? ketThuc)
    {
        var lt = await _lichThiService.GetLichThiByIdAsync(id);
        if (lt == null)
        {
            return Json(new { success = false, errors = new[] { "Không tìm thấy lịch thi" } });
        }
        if (await LoiKhongSuaDuocAsync(lt) is { } loi)
        {
            return Json(new { success = false, errors = new[] { loi } });
        }

        var trangThai = TrangThaiCua(lt);
        var dangDienRa = trangThai == TrangThaiLichThi.DangDienRa;
        var loiNhap = new List<string>();
        var bd = DocNgayGio(dangDienRa ? lt.ThoiGianBatDau.ToLocalTime().ToString(DinhDangNgayGio) : batDau,
            "Ngày giờ bắt đầu", loiNhap);
        var kt = DocNgayGio(ketThuc, "Ngày giờ kết thúc", loiNhap);
        if (loiNhap.Count > 0)
        {
            return Json(new { success = false, errors = loiNhap });
        }

        // Giữ nguyên đề, lớp, tên, ghi chú; chỉ thay thời gian rồi chạy lại toàn bộ kiểm tra như trang Sửa
        var vm = new LichThiFormVM
        {
            Id = lt.Id,
            TenLichThi = lt.TenLichThi,
            DeThiId = lt.DeThiId,
            ThoiGianBatDau = bd,
            ThoiGianKetThuc = kt,
            LopIds = lt.LichThiLops.Select(x => x.LopId).ToList(),
            PhongIds = lt.PhongLichThis.Select(x => x.PhongThiId).ToList(),
            GhiChu = lt.GhiChu
        };
        NapCauHinhVaoForm(vm, lt); // thời gian làm bài, số câu riêng dùng để kiểm tra khung giờ
        ModelState.Clear();
        var cacDe = await DeDuocChonAsync(lt.DeThiId);
        var (de, batDauUtc, ketThucUtc) = dangDienRa
            ? await ValidateDangDienRaAsync(vm, lt, cacDe)
            : await ValidateAsync(vm, cacDe, await _lichThiService.GetLopChoLichThiAsync(), boQuaId: id,
                phongCu: vm.PhongIds.ToHashSet());
        if (de == null)
        {
            ModelState.AddModelError(string.Empty, "Đề thi của lịch này không còn hợp lệ (chưa phát hành hoặc không thuộc quyền của bạn)");
        }
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct().ToList();
            return Json(new { success = false, errors });
        }

        if (lt.ThoiGianBatDau == batDauUtc && lt.ThoiGianKetThuc == ketThucUtc)
        {
            return Json(new { success = true, message = "Thời gian không thay đổi" });
        }

        await _lichThiService.UpdateLichThiAsync(new LichThi(lt) // đặt lại giờ thì quy tắc thi giữ nguyên
        {
            Id = id,
            TenLichThi = lt.TenLichThi,
            DeThiId = lt.DeThiId,
            ThoiGianBatDau = batDauUtc!.Value,
            ThoiGianKetThuc = ketThucUtc!.Value,
            // Giờ mới khớp đúng một ca trong danh mục thì gắn ca đó
            CaThiId = await CaThiKhopAsync(null, batDauUtc.Value, ketThucUtc.Value),
            GhiChu = lt.GhiChu ?? string.Empty
        }, vm.LopIds, vm.PhongIds);

        var moi = batDauUtc.Value.ToLocalTime();
        var moiKt = ketThucUtc.Value.ToLocalTime();
        var message = $"Đã đặt thời gian lịch thi \"{lt.TenLichThi}\": {moi:dd/MM/yyyy HH:mm} – " +
                      (moi.Date == moiKt.Date ? moiKt.ToString("HH:mm") : moiKt.ToString("dd/MM/yyyy HH:mm"));
        TempData["success"] = message;
        return Json(new { success = true, message });
    }

    // ===== Chấm điểm và quy tắc thi: chuyển giữa form và bản ghi =====
    private static LichThi CauHinhTuForm(LichThiFormVM vm)
    {
        var lt = new LichThi
        {
            MatKhauThi = string.IsNullOrWhiteSpace(vm.MatKhauThi) ? null : vm.MatKhauThi.Trim()
        };
        vm.GanVao(lt);
        return lt;
    }

    private static void NapCauHinhVaoForm(LichThiFormVM vm, LichThi lt)
    {
        vm.NapTu(lt);
        vm.MatKhauThi = lt.MatKhauThi;
    }

    // Quy tắc lấy từ nơi khác (kỳ thi, hoặc bản ghi đang bị khóa) thay cho giá trị trên form
    private void LayQuyTac(LichThiFormVM vm, CauHinhThi nguon)
    {
        vm.NapTu(nguon);
        foreach (var ten in CauHinhThiMapper.TenTruong)
        {
            ModelState.Remove(ten);
        }
    }

    private static bool KhacCauHinh(LichThi a, LichThi b) =>
        a.ThoiLuongRieng != b.ThoiLuongRieng || a.SoCauRieng != b.SoCauRieng || a.TongDiemRieng != b.TongDiemRieng ||
        a.DiemDat != b.DiemDat || a.SoLanThiToiDa != b.SoLanThiToiDa || a.TronCauHoi != b.TronCauHoi ||
        a.TronDapAn != b.TronDapAn || a.KiemTraRoiTab != b.KiemTraRoiTab ||
        a.SoLanCanhBaoRoiTab != b.SoLanCanhBaoRoiTab || a.ChanSaoChep != b.ChanSaoChep ||
        a.MatKhauThi != b.MatKhauThi || a.NoiQuy != b.NoiQuy || a.TinhDiemTungPhan != b.TinhDiemTungPhan ||
        a.YeuCauToanManHinh != b.YeuCauToanManHinh || a.GiamSatWebcam != b.GiamSatWebcam || a.PhutChupAnh != b.PhutChupAnh;

    // Kỳ thi mà người đang đăng nhập được thêm ca; null kèm lý do
    private async Task<(KyThi? KyThi, string? Loi)> KyThiDuocThemCaAsync(int kyThiId)
    {
        var kyThi = await _kyThiService.GetByIdAsync(kyThiId);
        if (kyThi == null)
        {
            return (null, "Không tìm thấy kỳ thi");
        }
        return User.QuanLyMoiDeThi() || kyThi.NguoiTaoId == _userManager.GetUserId(User)
            ? (kyThi, null)
            : (null, "Bạn chỉ được thêm ca thi vào kỳ thi do mình tạo");
    }

    private const string DinhDangNgayGio = "dd/MM/yyyy HH:mm";

    // "dd/MM/yyyy HH:mm" (24 giờ) -> DateTime giờ địa phương
    private static DateTime? DocNgayGio(string? s, string ten, List<string> loi)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            loi.Add($"Vui lòng nhập {ten.ToLower()}");
            return null;
        }
        if (DateTime.TryParseExact(s.Trim(), new[] { DinhDangNgayGio, "d/M/yyyy H:mm" },
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d))
        {
            return d;
        }
        loi.Add($"{ten} \"{s}\" không đúng định dạng dd/MM/yyyy HH:mm");
        return null;
    }

    // Tạo mới / sửa lịch "Sắp diễn ra": kiểm tra đầy đủ. Trả về đề + thời gian (UTC) đã chuẩn hóa.
    private async Task<(DeThiListItemVM? De, DateTime? BatDau, DateTime? KetThuc)> ValidateAsync(
        LichThiFormVM vm, List<DeThiListItemVM> cacDe, List<LopChonVM> cacLop, int? boQuaId, HashSet<int>? phongCu = null)
    {
        vm.PhongIds = vm.PhongIds.Where(id => id > 0).Distinct().ToList();
        vm.TenLichThi = vm.TenLichThi?.Trim() ?? string.Empty;
        vm.LopIds = vm.LopIds.Where(id => id > 0).Distinct().ToList();

        // Đề thi: đã phát hành + người dùng được chọn
        var de = cacDe.FirstOrDefault(d => d.Id == vm.DeThiId);
        if (vm.DeThiId > 0 && de == null)
        {
            ModelState.AddModelError(nameof(vm.DeThiId), "Đề thi không tồn tại, chưa phát hành hoặc không phải đề của bạn");
        }

        var (batDau, ketThuc) = DoiSangUtc(vm);
        if (batDau != null && ketThuc != null)
        {
            if (batDau < DateTime.UtcNow - DungSaiQuaKhu)
                ModelState.AddModelError(nameof(vm.ThoiGianBatDau), "Thời gian bắt đầu đã qua");
            KiemTraKhungGio(vm, de, batDau.Value, ketThuc.Value);
        }

        // Lớp: có ít nhất 1 lớp, lớp tồn tại, không trùng giờ với lịch thi khác của lớp đó
        const string keyLop = nameof(LichThiFormVM.LopIds);
        if (vm.LopIds.Count == 0)
        {
            ModelState.AddModelError(keyLop, "Vui lòng chọn ít nhất 1 lớp");
        }
        else if (vm.LopIds.Any(id => cacLop.All(l => l.Id != id)))
        {
            ModelState.AddModelError(keyLop, "Có lớp không tồn tại");
        }
        else if (batDau != null && ketThuc != null && ketThuc > batDau)
        {
            await KiemTraTrungGioAsync(vm.LopIds, batDau.Value, ketThuc.Value, boQuaId);
            await KiemTraXungDotAsync(vm, boQuaId, batDau.Value, ketThuc.Value);
        }

        // Phòng không bắt buộc; đã chọn thì phải đang dùng (hoặc lịch đã có sẵn) và đủ chỗ
        if (vm.PhongIds.Count > 0)
        {
            var phong = (await _danhMucThiService.GetPhongAsync()).Where(p => vm.PhongIds.Contains(p.Id)).ToList();
            if (phong.Count != vm.PhongIds.Count || phong.Any(p => !p.DangSuDung && phongCu?.Contains(p.Id) != true))
            {
                ModelState.AddModelError(nameof(vm.PhongIds), "Có phòng không tồn tại hoặc đã ngừng sử dụng");
            }
            else
            {
                var soThiSinh = await _lichThiService.DemThiSinhAsync(boQuaId, vm.LopIds);
                var sucChua = phong.Sum(p => p.SucChua);
                if (sucChua < soThiSinh)
                {
                    ModelState.AddModelError(nameof(vm.PhongIds),
                        $"Các phòng đã chọn chỉ chứa {sucChua} người, có {soThiSinh} thí sinh. Hãy chọn thêm phòng");
                }
            }
        }
        return (de, batDau, ketThuc);
    }

    // Sửa lịch "Đang diễn ra": chỉ đổi tên, ghi chú, giờ kết thúc (không sớm hơn hiện tại)
    private async Task<(DeThiListItemVM? De, DateTime? BatDau, DateTime? KetThuc)> ValidateDangDienRaAsync(
        LichThiFormVM vm, LichThi lt, List<DeThiListItemVM> cacDe)
    {
        vm.TenLichThi = vm.TenLichThi?.Trim() ?? string.Empty;
        var de = cacDe.FirstOrDefault(d => d.Id == lt.DeThiId);
        var batDau = lt.ThoiGianBatDau;
        var (_, ketThuc) = DoiSangUtc(vm);
        if (ketThuc != null)
        {
            if (ketThuc <= DateTime.UtcNow)
                ModelState.AddModelError(nameof(vm.ThoiGianKetThuc), "Lịch thi đang diễn ra: giờ kết thúc mới phải sau thời điểm hiện tại");
            KiemTraKhungGio(vm, de, batDau, ketThuc.Value);
            if (ketThuc > lt.ThoiGianKetThuc)
            {
                await KiemTraTrungGioAsync(vm.LopIds, batDau, ketThuc.Value, lt.Id); // kéo dài có thể đè lịch sau
                await KiemTraXungDotAsync(vm, lt.Id, batDau, ketThuc.Value);
            }
        }
        return (de, batDau, ketThuc);
    }

    // Giờ nhập là giờ địa phương (máy chủ) -> UTC
    private static (DateTime? BatDau, DateTime? KetThuc) DoiSangUtc(LichThiFormVM vm) => (
        vm.ThoiGianBatDau.HasValue ? DateTime.SpecifyKind(vm.ThoiGianBatDau.Value, DateTimeKind.Local).ToUniversalTime() : null,
        vm.ThoiGianKetThuc.HasValue ? DateTime.SpecifyKind(vm.ThoiGianKetThuc.Value, DateTimeKind.Local).ToUniversalTime() : null);

    private void KiemTraKhungGio(LichThiFormVM vm, DeThiListItemVM? de, DateTime batDau, DateTime ketThuc)
    {
        if (ketThuc <= batDau)
            ModelState.AddModelError(nameof(vm.ThoiGianKetThuc), "Thời gian kết thúc phải sau thời gian bắt đầu");
        else if (de != null && (ketThuc - batDau).TotalMinutes < (vm.ThoiLuongRieng ?? de.ThoiLuong))
            ModelState.AddModelError(nameof(vm.ThoiGianKetThuc),
                $"Khung giờ thi ({(ketThuc - batDau).TotalMinutes:0} phút) ngắn hơn thời gian làm bài ({vm.ThoiLuongRieng ?? de.ThoiLuong} phút)");

        if (de != null && vm.SoCauRieng > de.SoCauHoi)
            ModelState.AddModelError(vm.KyThiId == null ? nameof(vm.SoCauRieng) : nameof(vm.DeThiId),
                $"Đề {de.MaDeThi} chỉ có {de.SoCauHoi} câu, không đủ {vm.SoCauRieng} câu mỗi lượt thi");
    }

    private async Task KiemTraTrungGioAsync(IEnumerable<int> lopIds, DateTime batDau, DateTime ketThuc, int? boQuaId)
    {
        foreach (var t in await _lichThiService.GetLichTrungGioAsync(lopIds, batDau, ketThuc, boQuaId))
        {
            ModelState.AddModelError(nameof(LichThiFormVM.LopIds),
                $"Lớp {t.TenLop} bị trùng giờ với lịch thi \"{t.TenLichThi}\" " +
                $"({t.ThoiGianBatDau.ToLocalTime():dd/MM/yyyy HH:mm} – {t.ThoiGianKetThuc.ToLocalTime():HH:mm})");
        }
    }

    // Trùng phòng báo ở ô phòng; trùng giám thị, thí sinh báo ở ô lớp
    private async Task KiemTraXungDotAsync(LichThiFormVM vm, int? lichThiId, DateTime batDau, DateTime ketThuc)
    {
        foreach (var x in await _lichThiService.GetXungDotAsync(lichThiId, vm.LopIds, vm.PhongIds, batDau, ketThuc))
        {
            ModelState.AddModelError(x.LaPhong ? nameof(vm.PhongIds) : nameof(vm.LopIds), x.ThongBao);
        }
    }

    // Ca gắn với lịch thi: ca đang chọn (hoặc ca đầu tiên) có giờ đúng bằng khung giờ; không khớp thì null
    private async Task<int?> CaThiKhopAsync(int? caDaChon, DateTime batDau, DateTime ketThuc)
    {
        var khop = (await _danhMucThiService.GetCaThiAsync())
            .Where(c => c.Khop(batDau.ToLocalTime(), ketThuc.ToLocalTime()))
            .ToList();
        return khop.FirstOrDefault(c => c.Id == caDaChon)?.Id ?? khop.FirstOrDefault()?.Id;
    }

    // ===== Quyền / dữ liệu dùng chung =====

    private static string TrangThaiCua(LichThi lt) =>
        TrangThaiLichThi.Tinh(lt.ThoiGianBatDau, lt.ThoiGianKetThuc, DateTime.UtcNow, lt.TinhTrang);

    // Lịch đang hoặc đã diễn ra thì giữ lại; nháp, đã hủy, sắp diễn ra thì xóa được
    private static bool XoaDuoc(string trangThai) =>
        trangThai != TrangThaiLichThi.DangDienRa && trangThai != TrangThaiLichThi.DaKetThuc;

    // null = sửa được; ngược lại là lý do không sửa được
    private async Task<string?> LoiKhongSuaDuocAsync(LichThi lt)
    {
        if (!User.QuanLyMoiDeThi())
        {
            var gv = await GiaoVienHienTaiAsync();
            if (gv == null || gv.Id != lt.GiaoVienId)
                return "Bạn chỉ được sửa lịch thi do mình phụ trách";
        }
        if (TrangThaiCua(lt) == TrangThaiLichThi.DaKetThuc)
            return $"Lịch thi \"{lt.TenLichThi}\" đã kết thúc nên không sửa được";
        if (lt.TinhTrang == TinhTrangLichThi.DaHuy)
            return $"Lịch thi \"{lt.TenLichThi}\" đã hủy. Hãy khôi phục trước khi sửa";
        return null;
    }

    // Đề được chọn: đã phát hành; Admin = mọi đề, giảng viên = đề của mình.
    // giuDeId: khi sửa, luôn giữ đề hiện tại của lịch thi trong danh sách.
    private async Task<List<DeThiListItemVM>> DeDuocChonAsync(int? giuDeId = null)
    {
        var tatCa = await _deThiService.GetAllDeThiAsync();
        var ds = tatCa.Where(d => d.DaPhatHanh);
        if (!User.QuanLyMoiDeThi())
        {
            var gv = await GiaoVienHienTaiAsync();
            ds = ds.Where(d => (gv != null && d.GiaoVienId == gv.Id) || d.Id == giuDeId);
        }
        return ds.OrderBy(d => d.TenMonHoc).ThenBy(d => d.MaDeThi).ToList();
    }

    private async Task NapDuLieuForm(List<DeThiListItemVM> cacDe, List<LopChonVM>? cacLop = null)
    {
        ViewData["DeThiList"] = cacDe;
        ViewData["LopList"] = cacLop ?? await _lichThiService.GetLopChoLichThiAsync();
        ViewData["PhongList"] = await _danhMucThiService.GetPhongAsync();
        ViewData["CaThiList"] = await _danhMucThiService.GetCaThiAsync();
    }

    private async Task<GiaoVien?> GiaoVienHienTaiAsync()
    {
        var userId = _userManager.GetUserId(User);
        return userId == null ? null : await _cauHoiService.GetGiaoVienByUserIdAsync(userId);
    }

    #region  API CALLS

    public async Task<IActionResult> GetAllLichThi()
    {
        var bayGio = DateTime.UtcNow;
        var ds = await _lichThiService.GetAllLichThiAsync();
        if (await _lichThiService.LichThiDuocXemAsync(User) is { } duocXem)
        {
            ds = ds.Where(l => duocXem.Contains(l.Id)).ToList();
        }
        var data = ds.Select(l => new
        {
            l.Id,
            l.TenLichThi,
            l.DeThiId,
            l.MaDeThi,
            l.TenDeThi,
            l.TenMonHoc,
            l.ThoiLuong,
            // Giờ hiển thị theo múi giờ máy chủ; *Sort để DataTables sắp đúng thứ tự thời gian
            BatDau = l.ThoiGianBatDau.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
            KetThuc = l.ThoiGianKetThuc.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
            BatDauSort = l.ThoiGianBatDau.ToString("yyyyMMddHHmm"),
            CungNgay = l.ThoiGianBatDau.ToLocalTime().Date == l.ThoiGianKetThuc.ToLocalTime().Date,
            l.TenGiaoVien,
            l.GhiChu,
            Lops = string.Join(", ", l.Lops),
            l.SoSinhVien,
            Phongs = string.Join(", ", l.Phongs),
            TrangThai = TrangThaiLichThi.Tinh(l.ThoiGianBatDau, l.ThoiGianKetThuc, bayGio, l.TinhTrang),
            // Đang diễn ra: còn bao nhiêu phút; sắp diễn ra: còn bao lâu nữa bắt đầu
            ConLaiPhut = (int)Math.Ceiling(((bayGio < l.ThoiGianBatDau ? l.ThoiGianBatDau : l.ThoiGianKetThuc) - bayGio).TotalMinutes)
        });
        return Json(new { data });
    }

    // DELETE: /Admin/LichThi/Delete/5 - Cho AJAX xóa trực tiếp
    [HttpDelete]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> Delete(int id)
    {
        var lt = await _lichThiService.GetLichThiByIdAsync(id);
        if (lt == null)
        {
            return Json(new { success = false, message = "Không tìm thấy lịch thi" });
        }
        // Kiểm tra quyền: Admin hoặc giảng viên phụ trách
        if (!User.QuanLyMoiDeThi())
        {
            var gv = await GiaoVienHienTaiAsync();
            if (gv == null || gv.Id != lt.GiaoVienId)
            {
                return Json(new { success = false, message = "Bạn chỉ được xóa lịch thi do mình phụ trách" });
            }
        }
        // Không cho xóa nếu đang diễn ra hoặc đã kết thúc
        var trangThai = TrangThaiCua(lt);
        if (!XoaDuoc(trangThai))
        {
            return Json(new { success = false, message = $"Lịch thi \"{lt.TenLichThi}\" {trangThai} nên không xóa được" });
        }
        await _lichThiService.DeleteLichThiAsync(id);
        return Json(new { success = true, message = "Đã xóa lịch thi thành công" });
    }

    // GET: /Admin/LichThi/Delete/5 - Trang xác nhận xóa (dành cho user không JS)
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> DeleteConfirm(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }
        var lt = await _lichThiService.GetLichThiByIdAsync(id.Value);
        if (lt == null)
        {
            return NotFound();
        }
        // Kiểm tra quyền: Admin hoặc giảng viên phụ trách
        if (!User.QuanLyMoiDeThi())
        {
            var gv = await GiaoVienHienTaiAsync();
            if (gv == null || gv.Id != lt.GiaoVienId)
            {
                TempData["error"] = "Bạn chỉ được xóa lịch thi do mình phụ trách";
                return RedirectToAction("Index");
            }
        }
        // Không cho xóa nếu đang diễn ra hoặc đã kết thúc
        var trangThai = TrangThaiCua(lt);
        if (!XoaDuoc(trangThai))
        {
            TempData["error"] = $"Lịch thi \"{lt.TenLichThi}\" {trangThai} nên không xóa được";
            return RedirectToAction("Index");
        }
        return View("Delete", lt);
    }

    // POST: /Admin/LichThi/DeleteConfirm/5 - Trang xác nhận xóa (dành cho user không JS)
    [HttpPost, ActionName("DeleteConfirm")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Quyen.LichThiQuanLy)]
    public async Task<IActionResult> DeleteConfirmPost(int id)
    {
        var lt = await _lichThiService.GetLichThiByIdAsync(id);
        if (lt == null)
        {
            return NotFound();
        }
        // Kiểm tra lại quyền trước khi xóa
        if (!User.QuanLyMoiDeThi())
        {
            var gv = await GiaoVienHienTaiAsync();
            if (gv == null || gv.Id != lt.GiaoVienId)
            {
                TempData["error"] = "Bạn chỉ được xóa lịch thi do mình phụ trách";
                return RedirectToAction("Index");
            }
        }
        if (!XoaDuoc(TrangThaiCua(lt)))
        {
            TempData["error"] = $"Lịch thi \"{lt.TenLichThi}\" {TrangThaiCua(lt)} nên không xóa được";
            return RedirectToAction("Index");
        }
        await _lichThiService.DeleteLichThiAsync(id);
        TempData["success"] = $"Đã xóa lịch thi \"{lt.TenLichThi}\"";
        return RedirectToAction("Index");
    }

    #endregion
}
