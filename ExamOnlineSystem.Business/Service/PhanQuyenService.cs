using System.Security.Claims;
using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Utility;
using Microsoft.AspNetCore.Identity;

namespace ExamOnlineSystem.Business.Service;

// Quyền của vai trò lưu trong AspNetRoleClaims. Identity tự đưa các claim này vào cookie khi đăng nhập
// và nạp lại theo SecurityStampValidator, nên thay đổi có hiệu lực sau tối đa khoảng 1 phút.
public class PhanQuyenService : IPhanQuyenService
{
    // Đánh dấu vai trò đã được cấp quyền mặc định, để lần khởi động sau không cấp lại quyền Admin đã bỏ
    private const string LoaiDaKhoiTao = "quyen-da-khoi-tao";

    private readonly ApplicationDbContext _context;
    private readonly RoleManager<IdentityRole> _roleManager;

    public PhanQuyenService(ApplicationDbContext context, RoleManager<IdentityRole> roleManager)
    {
        _context = context;
        _roleManager = roleManager;
    }

    private static IEnumerable<string> VaiTroCauHinhDuoc => VaiTroLabel.TatCa.Where(r => r != SD.Role_Admin);

    public async Task KhoiTaoMacDinhAsync()
    {
        foreach (var ten in VaiTroLabel.TatCa)
        {
            var role = await LayHoacTaoVaiTroAsync(ten);
            if (!Quyen.MacDinh.TryGetValue(ten, out var macDinh))
            {
                continue;
            }

            var claims = await _roleManager.GetClaimsAsync(role);
            var daKhoiTao = claims.Where(c => c.Type == LoaiDaKhoiTao).Select(c => c.Value).ToHashSet();
            // Vai trò mới: cấp mọi quyền mặc định. Vai trò đã cấu hình: chỉ xét các quyền ra đời sau đó
            var lanDau = !daKhoiTao.Contains("1");
            var canXet = Quyen.BoSungSau.Where(q => !daKhoiTao.Contains(q)).ToList();
            if (!lanDau && canXet.Count == 0)
            {
                continue;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var cap = macDinh.Where(q => lanDau || canXet.Contains(q)).ToList();
            // Quyền mới kéo theo các quyền nó cần
            if (!lanDau)
            {
                cap = Quyen.ChuanHoa(cap).ToList();
            }
            foreach (var quyen in cap.Where(q => !claims.Any(c => c.Type == Quyen.LoaiClaim && c.Value == q)))
            {
                KiemTra(await _roleManager.AddClaimAsync(role, new Claim(Quyen.LoaiClaim, quyen)));
            }
            foreach (var dau in canXet.Concat(lanDau ? new[] { "1" } : Array.Empty<string>()))
            {
                KiemTra(await _roleManager.AddClaimAsync(role, new Claim(LoaiDaKhoiTao, dau)));
            }
            await transaction.CommitAsync();
        }
    }

    public async Task<Dictionary<string, HashSet<string>>> LayTatCaAsync()
    {
        var ketQua = new Dictionary<string, HashSet<string>>();
        foreach (var ten in VaiTroCauHinhDuoc)
        {
            var role = await _roleManager.FindByNameAsync(ten);
            ketQua[ten] = role == null
                ? new HashSet<string>()
                : (await _roleManager.GetClaimsAsync(role))
                    .Where(c => c.Type == Quyen.LoaiClaim)
                    .Select(c => c.Value)
                    .ToHashSet();
        }
        return ketQua;
    }

    public async Task<(bool Success, IEnumerable<string> Errors)> LuuAsync(
        IReadOnlyDictionary<string, IEnumerable<string>> chon)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        foreach (var ten in VaiTroCauHinhDuoc)
        {
            var role = await LayHoacTaoVaiTroAsync(ten);
            var moi = Quyen.ChuanHoa(chon.TryGetValue(ten, out var ds) ? ds : Enumerable.Empty<string>());
            var cu = (await _roleManager.GetClaimsAsync(role)).Where(c => c.Type == Quyen.LoaiClaim).ToList();

            var thayDoi = new List<IdentityResult>();
            foreach (var claim in cu.Where(c => !moi.Contains(c.Value)))
            {
                thayDoi.Add(await _roleManager.RemoveClaimAsync(role, claim));
            }
            foreach (var quyen in moi.Where(q => cu.All(c => c.Value != q)))
            {
                thayDoi.Add(await _roleManager.AddClaimAsync(role, new Claim(Quyen.LoaiClaim, quyen)));
            }

            var loi = thayDoi.Where(r => !r.Succeeded).SelectMany(r => r.Errors).Select(e => e.Description).ToList();
            if (loi.Count > 0)
            {
                return (false, loi); // chưa commit -> rollback
            }
        }

        await transaction.CommitAsync();
        return (true, Array.Empty<string>());
    }

    private async Task<IdentityRole> LayHoacTaoVaiTroAsync(string ten)
    {
        var role = await _roleManager.FindByNameAsync(ten);
        if (role == null)
        {
            role = new IdentityRole(ten);
            KiemTra(await _roleManager.CreateAsync(role));
        }
        return role;
    }

    private static void KiemTra(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Không khởi tạo được quyền: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}
