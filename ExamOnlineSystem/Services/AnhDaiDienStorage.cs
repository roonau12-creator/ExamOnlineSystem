namespace ExamOnlineSystem.Services;

// Ảnh đại diện của sinh viên: {ContentRoot}/App_Data/AnhDaiDien/{tên ngẫu nhiên}.{jpg|png|webp}
// Nằm ngoài wwwroot; chỉ xem qua action của cổng sinh viên (người đăng nhập chỉ xem được ảnh của mình).
public class AnhDaiDienStorage
{
    public const long KichThuocToiDa = 2 * 1024 * 1024; // 2 MB

    private readonly string _thuMuc;

    public AnhDaiDienStorage(IWebHostEnvironment env)
    {
        _thuMuc = Path.Combine(env.ContentRootPath, "App_Data", "AnhDaiDien");
    }

    // Trả về (tên file, lỗi). Kiểm tra nội dung thật của file, không tin tên file hay Content-Type
    public async Task<(string? TenFile, string? Loi)> LuuAsync(IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            return (null, "Vui lòng chọn ảnh");
        }
        if (file.Length > KichThuocToiDa)
        {
            return (null, "Ảnh không được lớn hơn 2 MB");
        }

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var b = ms.ToArray();
        var duoi = NhanDang(b);
        if (duoi == null)
        {
            return (null, "Chỉ nhận ảnh JPG, PNG hoặc WEBP");
        }

        Directory.CreateDirectory(_thuMuc);
        var ten = $"{Guid.NewGuid():N}.{duoi}";
        await File.WriteAllBytesAsync(Path.Combine(_thuMuc, ten), b);
        return (ten, null);
    }

    private static string? NhanDang(byte[] b)
    {
        if (b.Length < 12) return null;
        if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "jpg";
        if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "png";
        if (b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 &&
            b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return "webp";
        return null;
    }

    // null nếu tên file không hợp lệ (chặn path traversal)
    public string? DuongDan(string? tenFile) =>
        !string.IsNullOrEmpty(tenFile) && Path.GetFileName(tenFile) == tenFile
            ? Path.Combine(_thuMuc, tenFile)
            : null;

    public static string ContentType(string tenFile) => Path.GetExtension(tenFile) switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "image/jpeg"
    };

    public void Xoa(string? tenFile)
    {
        var duongDan = DuongDan(tenFile);
        if (duongDan != null && File.Exists(duongDan))
        {
            File.Delete(duongDan);
        }
    }
}
