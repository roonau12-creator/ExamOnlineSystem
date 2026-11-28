using ExamOnlineSystem.Models.ViewModels;

namespace ExamOnlineSystem.Services;

// Nội dung các báo cáo kết quả thi
public static class BaoCaoKetQua
{
    // Bảng điểm một lịch thi; thongKe: số câu theo Id lượt thi
    public static BaoCaoBang LichThi(KetQuaThiChiTietVM vm, IReadOnlyDictionary<int, ThongKeCauVM> thongKe, bool daXacNhan)
    {
        var th = vm.TongHop;
        var bc = new BaoCaoBang { TieuDe = $"BẢNG ĐIỂM - {th.TenLichThi}" };
        bc.DongDau.Add($"Môn học: {th.TenMonHoc} | Đề thi: {th.MaDeThi} - {th.TenDeThi} | Thang điểm: {th.TongDiem:0.##} | " +
                       $"Điểm đạt: {th.DiemDat:0.##}/10");
        bc.DongDau.Add($"Thời gian: {th.ThoiGianBatDau.ToLocalTime():dd/MM/yyyy HH:mm} – " +
                       $"{th.ThoiGianKetThuc.ToLocalTime():dd/MM/yyyy HH:mm} | Giảng viên: {th.TenGiaoVien}");
        if (!daXacNhan)
        {
            bc.DongDau.Add("KẾT QUẢ CHƯA XÁC NHẬN - điểm có thể còn thay đổi");
        }
        bc.Cot.AddRange(new CotBaoCao[]
        {
            new("STT", 1, true), new("Mã sinh viên", 2.6), new("Họ tên", 5), new("Mã lớp", 2.2), new("Tên lớp", 0),
            new("Trạng thái", 2.4), new("Số lần thi", 0, true), new("Bắt đầu", 0), new("Nộp bài", 0),
            new("Thời gian làm bài (phút)", 1.8, true), new("Đúng", 1.1, true), new("Sai", 1.1, true),
            new("Một phần", 1.3, true), new("Bỏ trống", 1.3, true), new("Điểm", 1.3, true),
            new("Điểm hệ 10", 1.4, true), new("Xếp loại", 2), new("Kết quả", 2)
        });
        for (var i = 0; i < vm.SinhViens.Count; i++)
        {
            var sv = vm.SinhViens[i];
            // Lượt đang làm dở chưa có số câu đúng / sai
            var tk = sv.TrangThai == 2 && sv.LanThiId != null ? thongKe.GetValueOrDefault(sv.LanThiId.Value) : null;
            bc.Dong.Add(new object?[]
            {
                i + 1, sv.MaSinhVien, sv.HoTen, sv.MaLop, sv.TenLop, KetQuaLabel.TenTrangThai(sv.TrangThai), sv.SoLanThi,
                sv.ThoiGianBatDau?.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
                sv.ThoiGianNopBai?.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
                sv.SoPhutLamBai, tk?.Dung, tk?.Sai, tk?.MotPhan, tk?.BoTrong, sv.Diem, sv.DiemHe10,
                sv.Diem == null && sv.TrangThai != 2 ? null : sv.XepLoai, // chưa nộp bài thì không có gì để chấm
                KetQuaLabel.TenDat(sv.DiemHe10, sv.DiemDat)
            });
        }
        bc.DongCuoi.Add($"Sĩ số {th.SoSinhVien} | Đã nộp {th.SoDaNop} | Đang làm {th.SoDangThi} | Chưa thi {th.SoChuaThi} | " +
                        $"Chưa chấm {th.SoChuaCham}");
        bc.DongCuoi.Add($"Điểm TB (hệ 10): {th.DiemTrungBinhHe10?.ToString("0.##") ?? "—"} | " +
                        $"Cao nhất: {th.DiemCaoNhatHe10?.ToString("0.##") ?? "—"} | " +
                        $"Thấp nhất: {th.DiemThapNhatHe10?.ToString("0.##") ?? "—"} | " +
                        $"Đạt: {th.SoDat}/{th.SoCoDiem} ({th.TiLeDat}%)");
        return bc;
    }

    // Kết quả tra cứu trên nhiều lịch thi
    public static BaoCaoBang TraCuu(IReadOnlyList<DongKetQuaVM> dong, string moTaLoc)
    {
        var bc = new BaoCaoBang { TieuDe = "KẾT QUẢ THI" };
        bc.DongDau.Add(moTaLoc);
        bc.Cot.AddRange(new CotBaoCao[]
        {
            new("STT", 1, true), new("Mã sinh viên", 2.3), new("Họ tên", 4), new("Mã lớp", 1.9), new("Môn thi", 3.2),
            new("Lịch thi", 3.8), new("Ngày thi", 1.9), new("Phút làm", 1.2, true), new("Đúng", 1, true),
            new("Sai", 1, true), new("Điểm", 1.2, true), new("Hệ 10", 1.2, true), new("Kết quả", 1.9),
            new("Tổng điểm", 0, true), new("Công bố", 0)
        });
        for (var i = 0; i < dong.Count; i++)
        {
            var d = dong[i];
            bc.Dong.Add(new object?[]
            {
                i + 1, d.MaSinhVien, d.HoTen, d.MaLop, d.TenMonHoc, d.TenLichThi, d.NgayThi.ToLocalTime().ToString("dd/MM/yyyy"),
                Phut(d.ThoiGianLam), d.ThongKe?.Dung, d.ThongKe?.Sai, d.Diem, d.DiemHe10, d.KetQua, d.TongDiem,
                d.DaCongBo ? "Đã công bố" : "Chưa công bố"
            });
        }
        bc.DongCuoi.Add($"Tổng số: {dong.Count} dòng | Đạt: {dong.Count(d => d.DiemHe10 >= d.DiemDat)} | " +
                        $"Không đạt: {dong.Count(d => d.DiemHe10 < d.DiemDat)} | Chưa có điểm: {dong.Count(d => d.Diem == null)}");
        if (dong.Any(d => !d.DaCongBo))
        {
            bc.DongCuoi.Add("Có kết quả chưa được xác nhận, điểm các dòng đó có thể còn thay đổi.");
        }
        return bc;
    }

    // Bảng điểm cá nhân: chỉ nhận các dòng đã công bố
    public static BaoCaoBang CaNhan(IReadOnlyList<DongKetQuaVM> dong, string maSinhVien, string hoTen, string maLop)
    {
        var bc = new BaoCaoBang { TieuDe = "BẢNG ĐIỂM THI CÁ NHÂN" };
        bc.DongDau.Add($"Họ tên: {hoTen} | Mã sinh viên: {maSinhVien} | Lớp: {maLop}");
        bc.DongDau.Add("Gồm các kết quả đã được công bố. Lịch thi nhiều lượt tính lượt điểm cao nhất.");
        bc.Cot.AddRange(new CotBaoCao[]
        {
            new("STT", 1, true), new("Môn thi", 4.5), new("Lịch thi", 6), new("Ngày thi", 2.1), new("Số lượt", 1.3, true),
            new("Phút làm", 1.4, true), new("Đúng", 1.1, true), new("Sai", 1.1, true), new("Một phần", 1.4, true),
            new("Bỏ trống", 1.4, true), new("Điểm", 1.3, true), new("Hệ 10", 1.3, true), new("Xếp loại", 2),
            new("Kết quả", 1.8), new("Tổng điểm", 0, true)
        });
        for (var i = 0; i < dong.Count; i++)
        {
            var d = dong[i];
            bc.Dong.Add(new object?[]
            {
                i + 1, d.TenMonHoc, d.TenLichThi, d.NgayThi.ToLocalTime().ToString("dd/MM/yyyy"), d.SoLuot,
                Phut(d.ThoiGianLam), d.ThongKe?.Dung, d.ThongKe?.Sai, d.ThongKe?.MotPhan, d.ThongKe?.BoTrong,
                d.Diem, d.DiemHe10, d.Diem == null && d.TrangThai != 2 ? null : d.XepLoai, d.KetQua, d.TongDiem
            });
        }
        var coDiem = dong.Where(d => d.DiemHe10 != null).ToList();
        bc.DongCuoi.Add($"Số bài có điểm: {coDiem.Count} | Đạt: {coDiem.Count(d => d.DiemHe10 >= d.DiemDat)} | " +
                        $"Điểm trung bình (hệ 10): {(coDiem.Count > 0 ? coDiem.Average(d => d.DiemHe10!.Value).ToString("0.00") : "—")}");
        return bc;
    }

    private static int? Phut(TimeSpan? t) => t == null ? null : (int)Math.Round(t.Value.TotalMinutes);
}
