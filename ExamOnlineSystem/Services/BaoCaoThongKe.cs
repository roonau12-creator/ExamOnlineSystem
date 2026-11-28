using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Services;

// Nội dung file xuất của trang thống kê kết quả thi: bảng tổng quan và ba bảng theo nhóm
public static class BaoCaoThongKe
{
    public static BaoCaoBang[] KetQua(ThongKeKetQuaVM vm)
    {
        var tong = vm.Tong;
        var tongQuan = new BaoCaoBang { TieuDe = "THỐNG KÊ KẾT QUẢ THI", TenTrang = "Tổng quan" };
        tongQuan.DongDau.Add(MoTaLoc(vm));
        tongQuan.Cot.AddRange(new CotBaoCao[] { new("Chỉ số", 7), new("Giá trị", 4, true) });
        tongQuan.Dong.AddRange(new[]
        {
            new object?[] { "Tổng số thí sinh", tong.SoThiSinh },
            new object?[] { "Thí sinh đã thi", tong.SoThiSinhDaThi },
            new object?[] { "Tổng số kỳ thi", vm.SoKyThi },
            new object?[] { "Tổng số ca thi", tong.SoCaThi },
            new object?[] { "Tổng số lượt thi", tong.SoLuotThi },
            new object?[] { "Số bài có điểm", tong.SoBaiCoDiem },
            new object?[] { "Số bài đạt", tong.SoDat },
            new object?[] { "Số bài không đạt", tong.SoKhongDat },
            new object?[] { "Điểm trung bình (thang 10)", tong.DiemTrungBinh },
            new object?[] { "Tỷ lệ đạt (%)", tong.TiLeDat }
        });
        tongQuan.DongCuoi.Add("Đạt / không đạt đếm theo bài thi: mỗi sinh viên ở mỗi lịch thi một bài, lấy điểm cao nhất.");

        return new[]
        {
            tongQuan,
            BangNhom("THEO KHOA", "Theo khoa", "Khoa", vm.TheoKhoa),
            BangNhom("THEO MÔN HỌC", "Theo môn học", "Môn học", vm.TheoMon),
            BangNhom("THEO KỲ THI", "Theo kỳ thi", "Kỳ thi", vm.TheoKyThi)
        };
    }

    private static BaoCaoBang BangNhom(string tieuDe, string tenTrang, string tenNhom, List<NhomKetQuaVM> nhom)
    {
        var bc = new BaoCaoBang { TieuDe = tieuDe, TenTrang = tenTrang };
        bc.Cot.AddRange(new CotBaoCao[]
        {
            new("STT", 1, true), new(tenNhom, 8), new("Thí sinh", 2.2, true), new("Đã thi", 2, true),
            new("Lượt thi", 2, true), new("Ca thi", 1.8, true), new("Bài có điểm", 2.2, true), new("Đạt", 1.6, true),
            new("Không đạt", 2.2, true), new("Điểm TB", 2, true), new("Tỷ lệ đạt (%)", 2.2, true)
        });
        for (var i = 0; i < nhom.Count; i++)
        {
            var n = nhom[i];
            bc.Dong.Add(new object?[]
            {
                i + 1, n.Ten, n.SoThiSinh, n.SoThiSinhDaThi, n.SoLuotThi, n.SoCaThi, n.SoBaiCoDiem, n.SoDat,
                n.SoKhongDat, n.DiemTrungBinh, n.TiLeDat
            });
        }
        return bc;
    }

    private static string MoTaLoc(ThongKeKetQuaVM vm)
    {
        var loc = vm.Loc;
        var ds = new List<string>
        {
            loc.TinhMoiDiem ? "Điểm: mọi bài đã có điểm (gồm chưa xác nhận)" : "Điểm: chỉ kết quả đã xác nhận"
        };
        if (loc.KhoaId != null) ds.Add($"Khoa: {vm.Khoas.FirstOrDefault(x => x.Id == loc.KhoaId)?.Ten}");
        if (loc.MonHocId != null) ds.Add($"Môn: {vm.MonHocs.FirstOrDefault(x => x.Id == loc.MonHocId)?.Ten}");
        if (loc.KyThiId == BoLocThongKeKetQua.KhongThuocKyThi) ds.Add("Lịch thi không thuộc kỳ thi nào");
        else if (loc.KyThiId != null) ds.Add($"Kỳ thi: {vm.KyThis.FirstOrDefault(x => x.Id == loc.KyThiId)?.Ten}");
        if (loc.TuNgay != null) ds.Add($"Từ ngày {loc.TuNgay:dd/MM/yyyy}");
        if (loc.DenNgay != null) ds.Add($"Đến ngày {loc.DenNgay:dd/MM/yyyy}");
        return string.Join(" | ", ds);
    }
}
