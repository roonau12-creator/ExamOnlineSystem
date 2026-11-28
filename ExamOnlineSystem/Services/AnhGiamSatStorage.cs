using ExamOnlineSystem.Models;

namespace ExamOnlineSystem.Services;

// Ảnh webcam của lượt thi: {ContentRoot}/App_Data/AnhGiamSat/{LanThiId}/{tên ngẫu nhiên}.jpg
// Nằm ngoài wwwroot nên chỉ xem được qua action có kiểm tra quyền coi thi.
public class AnhGiamSatStorage
{
    private readonly string _thuMuc;

    public AnhGiamSatStorage(IWebHostEnvironment env)
    {
        _thuMuc = Path.Combine(env.ContentRootPath, "App_Data", "AnhGiamSat");
    }

    // Chỉ nhận JPEG nhỏ do trang làm bài chụp. Trả về tên file đã lưu, hoặc null nếu dữ liệu không hợp lệ
    public async Task<string?> LuuAsync(int lanThiId, IFormFile? file)
    {
        if (file == null || file.Length < 100 || file.Length > QuyTacGiamSat.KichThuocAnhToiDa)
        {
            return null;
        }
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var b = ms.ToArray();
        // Kiểm tra nội dung thật (dấu đầu và cuối của JPEG), không tin tên file hay Content-Type
        if (b[0] != 0xFF || b[1] != 0xD8 || b[2] != 0xFF || b[^2] != 0xFF || b[^1] != 0xD9)
        {
            return null;
        }
        var thuMuc = Path.Combine(_thuMuc, lanThiId.ToString());
        Directory.CreateDirectory(thuMuc);
        var ten = $"{Guid.NewGuid():N}.jpg";
        await File.WriteAllBytesAsync(Path.Combine(thuMuc, ten), b);
        return ten;
    }

    // null nếu tên file không hợp lệ (chặn path traversal)
    public string? DuongDan(int lanThiId, string tenFile) =>
        Path.GetFileName(tenFile) == tenFile && tenFile.EndsWith(".jpg", StringComparison.Ordinal)
            ? Path.Combine(_thuMuc, lanThiId.ToString(), tenFile)
            : null;

    public void Xoa(int lanThiId, string tenFile)
    {
        var duongDan = DuongDan(lanThiId, tenFile);
        if (duongDan != null && File.Exists(duongDan))
        {
            File.Delete(duongDan);
        }
    }
}
