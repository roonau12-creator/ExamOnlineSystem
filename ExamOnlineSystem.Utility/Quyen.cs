namespace ExamOnlineSystem.Utility;

// Một quyền hiển thị trên trang "Phân quyền". KemTheo: các quyền tự được cấp cùng (không có thì quyền này vô dụng)
public record ThongTinQuyen(string Ma, string Nhom, string Ten, params string[] KemTheo);

// Các quyền Admin bật/tắt được cho từng vai trò. Lưu thành claim của vai trò (bảng AspNetRoleClaims),
// controller gắn [Authorize(Policy = Quyen.X)].
// Quản lý tài khoản, phân quyền, bảo mật, khoa, năm học, giảng viên luôn chỉ dành cho Admin,
// không đưa vào đây để không ai tự nâng quyền cho mình được.
public static class Quyen
{
    public const string LoaiClaim = "quyen";

    public const string ThongKeXem = "ThongKe.Xem";
    public const string DanhMucQuanLy = "DanhMuc.QuanLy";
    public const string SinhVienQuanLy = "SinhVien.QuanLy";

    public const string CauHoiXem = "CauHoi.Xem";
    public const string CauHoiQuanLy = "CauHoi.QuanLy";

    public const string DeThiQuanLy = "DeThi.QuanLy";
    public const string DeThiMoiGiangVien = "DeThi.MoiGiangVien";

    public const string LichThiXem = "LichThi.Xem";
    public const string LichThiXemTatCa = "LichThi.XemTatCa";
    public const string LichThiQuanLy = "LichThi.QuanLy";

    public const string KetQuaTheoDoi = "KetQua.TheoDoi";
    public const string KetQuaBaiLam = "KetQua.BaiLam";
    public const string KetQuaChamBai = "KetQua.ChamBai";
    public const string KetQuaXacNhan = "KetQua.XacNhan";

    public const string DuThi = "DuThi";

    public static readonly IReadOnlyList<ThongTinQuyen> TatCa = new ThongTinQuyen[]
    {
        new(ThongKeXem, "Thống kê", "Xem dashboard và thống kê"),
        new(DanhMucQuanLy, "Danh mục", "Bộ môn (xem), môn học, học phần, lớp, lớp học phần"),
        new(SinhVienQuanLy, "Danh mục", "Quản lý hồ sơ sinh viên"),
        new(CauHoiXem, "Ngân hàng câu hỏi", "Xem chi tiết câu hỏi và ảnh minh họa (có đáp án)"),
        new(CauHoiQuanLy, "Ngân hàng câu hỏi", "Quản lý danh mục, câu hỏi, đáp án", CauHoiXem),
        new(DeThiQuanLy, "Đề thi", "Soạn và phát hành đề thi", CauHoiXem),
        new(DeThiMoiGiangVien, "Đề thi", "Sửa đề thi, lịch thi của mọi giảng viên (không chỉ của mình)"),
        new(LichThiXem, "Lịch thi", "Xem lịch thi (chỉ lịch được phân công coi thi)"),
        new(LichThiXemTatCa, "Lịch thi", "Xem mọi lịch thi, không cần phân công", LichThiXem),
        new(LichThiQuanLy, "Lịch thi", "Tạo, sửa, xóa lịch thi và phân công giám thị", LichThiXemTatCa, LichThiXem),
        new(KetQuaTheoDoi, "Kết quả thi", "Theo dõi tiến độ làm bài và điểm, xem trang giám sát thi", LichThiXem),
        new(KetQuaBaiLam, "Kết quả thi", "Xem bài làm chi tiết, xuất bảng điểm", KetQuaTheoDoi, LichThiXem),
        new(KetQuaChamBai, "Chấm thi", "Chấm bài, sửa điểm, tiếp nhận và đề xuất phúc khảo (lịch mình phụ trách hoặc được phân công chấm)"),
        new(KetQuaXacNhan, "Chấm thi", "Xác nhận, công bố kết quả và phê duyệt phúc khảo (lịch mình phụ trách)", KetQuaTheoDoi, LichThiXem),
        new(DuThi, "Dự thi", "Làm bài thi, xem kết quả của chính mình (cần hồ sơ sinh viên)"),
    };

    // Quyền ban đầu của từng vai trò, chỉ dùng khi vai trò chưa từng được cấu hình.
    // Admin không có trong danh sách vì luôn có mọi quyền quản trị
    public static readonly IReadOnlyDictionary<string, string[]> MacDinh = new Dictionary<string, string[]>
    {
        [SD.Role_Teacher] = new[]
        {
            ThongKeXem, DanhMucQuanLy, SinhVienQuanLy, CauHoiXem, CauHoiQuanLy, DeThiQuanLy,
            LichThiXem, LichThiXemTatCa, LichThiQuanLy, KetQuaTheoDoi, KetQuaBaiLam, KetQuaChamBai, KetQuaXacNhan
        },
        [SD.Role_ExamManager] = new[]
        {
            CauHoiXem, DeThiQuanLy, DeThiMoiGiangVien,
            LichThiXem, LichThiXemTatCa, LichThiQuanLy, KetQuaTheoDoi, KetQuaBaiLam, KetQuaChamBai, KetQuaXacNhan
        },
        [SD.Role_Grader] = new[] { KetQuaChamBai },
        [SD.Role_Examiner] = new[] { LichThiXem, KetQuaTheoDoi },
        [SD.Role_Student] = new[] { DuThi },
        [SD.Role_Candidate] = new[] { DuThi },
    };

    // Quyền ra đời sau lần cấu hình đầu: vai trò đã cấu hình được cấp thêm đúng một lần (theo MacDinh),
    // Admin bỏ đi thì các lần khởi động sau không cấp lại
    public static readonly string[] BoSungSau = { KetQuaChamBai, KetQuaXacNhan };

    // Bỏ mã lạ và thêm các quyền kèm theo
    public static HashSet<string> ChuanHoa(IEnumerable<string> chon)
    {
        var tapChon = chon.ToHashSet();
        var ketQua = new HashSet<string>();
        foreach (var q in TatCa.Where(q => tapChon.Contains(q.Ma)))
        {
            ketQua.Add(q.Ma);
            ketQua.UnionWith(q.KemTheo);
        }
        return ketQua;
    }
}
