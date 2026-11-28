using System.Security.Claims;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Services;

// Dữ liệu khung trang cổng sinh viên cho request hiện tại (đọc một lần, dùng cho cả thanh bên và thanh trên cùng)
public class CongSinhVienContext
{
    private readonly IHttpContextAccessor _http;
    private readonly ISinhVienService _sinhVienService;
    private readonly IThongBaoService _thongBaoService;
    private CongSinhVienLayoutVM? _daDoc;

    public CongSinhVienContext(IHttpContextAccessor http, ISinhVienService sinhVienService, IThongBaoService thongBaoService)
    {
        _http = http;
        _sinhVienService = sinhVienService;
        _thongBaoService = thongBaoService;
    }

    public async Task<CongSinhVienLayoutVM> GetAsync()
    {
        if (_daDoc != null)
        {
            return _daDoc;
        }

        var user = _http.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        var vm = new CongSinhVienLayoutVM { HoTen = user?.Identity?.Name ?? "" };
        if (userId == null)
        {
            return _daDoc = vm;
        }

        vm.Chuong = await _thongBaoService.GetChuongAsync(userId);
        var sinhVienId = await _sinhVienService.GetSinhVienIdByUserIdAsync(userId);
        var sv = sinhVienId == null ? null : await _sinhVienService.GetSinhVienByIdAsync(sinhVienId.Value);
        if (sv != null)
        {
            vm.CoHoSo = true;
            vm.HoTen = sv.HoTen;
            vm.MaSinhVien = sv.MaSinhVien;
            vm.MaLop = sv.Lop?.MaLop;
            vm.TenKhoa = sv.Khoa?.TenKhoa;
            vm.AnhDaiDien = sv.AnhDaiDien;
        }
        return _daDoc = vm;
    }
}
