using ExamOnlineSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Nhật ký lượt thi và các thao tác của giám thị. Nơi gọi đã kiểm tra người thao tác có quyền với thí sinh đó
public partial class LamBaiService
{
    // Gõ bài tự luận lưu liên tục: các lần lưu cùng một câu trong khoảng này gộp thành một dòng nhật ký
    private static readonly TimeSpan GopTuLuan = TimeSpan.FromMinutes(2);

    // Thêm một dòng nhật ký, được lưu cùng lần SaveChanges kế tiếp
    private void GhiNhatKy(LanThi lanThi, LoaiNhatKy loai, string moTa, DateTime luc, string? nguoi = null)
    {
        _context.NhatKyThis.Add(new NhatKyThi
        {
            LanThi = lanThi,
            Loai = loai,
            MoTa = moTa.Length <= 500 ? moTa : moTa[..500],
            ThoiGian = luc,
            IpAddress = nguoi == null ? lanThi.IpGanNhat : null, // IP của thí sinh, không gán cho thao tác của giám thị
            NguoiThucHien = nguoi
        });
    }

    private async Task GhiSuaTuLuanAsync(LanThi lanThi, int cau, int soKyTu, DateTime luc)
    {
        var dau = $"Sửa bài tự luận câu {cau} (";
        var moTa = $"{dau}{soKyTu:N0} ký tự)";
        var tu = luc - GopTuLuan;
        var cu = await _context.NhatKyThis
            .Where(x => x.LanThiId == lanThi.Id && x.Loai == LoaiNhatKy.TraLoi && x.ThoiGian >= tu && x.MoTa.StartsWith(dau))
            .OrderByDescending(x => x.ThoiGian)
            .FirstOrDefaultAsync();
        if (cu == null)
        {
            GhiNhatKy(lanThi, LoaiNhatKy.TraLoi, moTa, luc);
            return;
        }
        cu.MoTa = moTa;
        cu.ThoiGian = luc;
        cu.IpAddress = lanThi.IpGanNhat;
    }

    public async Task<(bool Success, string Message)> CanhBaoAsync(int lanThiId, string? noiDung, string nguoi)
    {
        noiDung = noiDung?.Trim();
        if (string.IsNullOrEmpty(noiDung) || noiDung.Length > QuyTacGiamSat.KyTuCanhBaoToiDa)
        {
            return (false, $"Nhập nội dung nhắc nhở, tối đa {QuyTacGiamSat.KyTuCanhBaoToiDa} ký tự");
        }
        var (lanThi, loi) = await LayLuotDangLamAsync(lanThiId);
        if (lanThi == null)
        {
            return (false, loi!);
        }
        GhiNhatKy(lanThi, LoaiNhatKy.CanhBao, noiDung, DateTime.UtcNow, nguoi);
        await _context.SaveChangesAsync();
        return (true, "Đã gửi lời nhắc tới thí sinh");
    }

    public async Task<(bool Success, string Message)> DinhChiAsync(int lanThiId, string? lyDo, string nguoi)
    {
        lyDo = lyDo?.Trim();
        if (string.IsNullOrEmpty(lyDo) || lyDo.Length > QuyTacGiamSat.KyTuCanhBaoToiDa)
        {
            return (false, $"Nhập lý do đình chỉ, tối đa {QuyTacGiamSat.KyTuCanhBaoToiDa} ký tự");
        }
        var (lanThi, loi) = await LayLuotDangLamAsync(lanThiId);
        if (lanThi == null)
        {
            return (false, loi!);
        }
        var duThi = lanThi.SinhVienDuThi!;
        await ChamVaDongAsync(lanThi, duThi, duThi.LichThi!.DeThi!, QuyTacLuotThi.LanThiBiDinhChi, DateTime.UtcNow, lyDo, nguoi);
        return (true, "Đã đình chỉ bài thi");
    }

    public async Task<(bool Success, string Message)> CongGioAsync(int lanThiId, int phutThem, string? lyDo, string nguoi)
    {
        lyDo = lyDo?.Trim();
        if (phutThem < 1 || phutThem > QuyTacGiamSat.PhutMoiLanToiDa)
        {
            return (false, $"Số phút cộng thêm từ 1 đến {QuyTacGiamSat.PhutMoiLanToiDa}");
        }
        if (string.IsNullOrEmpty(lyDo) || lyDo.Length > QuyTacGiamSat.KyTuCanhBaoToiDa)
        {
            return (false, $"Nhập lý do cộng giờ, tối đa {QuyTacGiamSat.KyTuCanhBaoToiDa} ký tự");
        }
        var (lanThi, loi) = await LayLuotDangLamAsync(lanThiId);
        if (lanThi == null)
        {
            return (false, loi!);
        }
        if (lanThi.PhutBuThem + phutThem > QuyTacGiamSat.PhutBuThemToiDa)
        {
            return (false, $"Một lượt thi chỉ được cộng tổng cộng {QuyTacGiamSat.PhutBuThemToiDa} phút (đã cộng {lanThi.PhutBuThem})");
        }
        lanThi.PhutBuThem += phutThem;
        GhiNhatKy(lanThi, LoaiNhatKy.CongGio, $"Bạn được cộng thêm {phutThem} phút làm bài. Lý do: {lyDo}", DateTime.UtcNow, nguoi);
        await _context.SaveChangesAsync();
        return (true, $"Đã cộng thêm {phutThem} phút");
    }

    public async Task<(bool Success, string Message)> ChoThiTiepAsync(int lanThiId, int phutThem, string? lyDo, string nguoi)
    {
        lyDo = lyDo?.Trim();
        if (phutThem < 0 || phutThem > QuyTacGiamSat.PhutMoiLanToiDa)
        {
            return (false, $"Số phút bù từ 0 đến {QuyTacGiamSat.PhutMoiLanToiDa}");
        }
        if (string.IsNullOrEmpty(lyDo) || lyDo.Length > QuyTacGiamSat.KyTuCanhBaoToiDa)
        {
            return (false, $"Nhập lý do cho thi tiếp, tối đa {QuyTacGiamSat.KyTuCanhBaoToiDa} ký tự");
        }

        var lanThi = await LayLuotKemLichAsync(lanThiId);
        if (lanThi == null)
        {
            return (false, "Không tìm thấy lượt thi");
        }
        var duThi = lanThi.SinhVienDuThi!;
        var lichThi = duThi.LichThi!;
        if (lanThi.TrangThai != QuyTacLuotThi.LanThiBiDinhChi)
        {
            return (false, "Lượt thi này không bị đình chỉ");
        }
        if (lichThi.TinhTrang != TinhTrangLichThi.CongBo)
        {
            return (false, "Lịch thi không còn hiệu lực");
        }
        if (lichThi.NgayXacNhanKetQua != null)
        {
            return (false, "Kết quả đã xác nhận nên không mở lại bài thi được");
        }
        if (await _context.LanThis.AnyAsync(l => l.SinhVienDuThiId == duThi.Id && l.Id != lanThi.Id &&
                                                  (l.LanThu > lanThi.LanThu || l.TrangThai == 0)))
        {
            return (false, "Thí sinh đã có lượt thi khác sau lượt này");
        }
        if (await _context.LichSuDiems.AnyAsync(x => x.LanThiId == lanThi.Id) ||
            await _context.PhucKhaos.AnyAsync(x => x.LanThiId == lanThi.Id))
        {
            return (false, "Bài đã được giám khảo chấm nên không mở lại được");
        }
        if (lanThi.PhutBuThem + phutThem > QuyTacGiamSat.PhutBuThemToiDa)
        {
            return (false, $"Một lượt thi chỉ được cộng tổng cộng {QuyTacGiamSat.PhutBuThemToiDa} phút (đã cộng {lanThi.PhutBuThem})");
        }

        var now = DateTime.UtcNow;
        var hanMoi = QuyTacLuotThi.HanNop(lanThi.ThoiGianBatDau, lichThi.ThoiLuongThi(lichThi.DeThi!),
            lichThi.ThoiGianKetThuc, lanThi.PhutBuThem + phutThem);
        if (hanMoi <= now.AddSeconds(30))
        {
            var can = (int)Math.Ceiling((now - hanMoi).TotalMinutes) + 1;
            return (false, $"Giờ làm bài đã hết: cần bù thêm ít nhất {phutThem + can} phút");
        }

        // Điểm chấm tự động lúc khóa bài được tính lại khi nộp
        foreach (var baiLam in await _context.BaiLams.Where(b => b.LanThiId == lanThi.Id).ToListAsync())
        {
            baiLam.Diem = null;
        }
        lanThi.TrangThai = 0;
        lanThi.ThoiGianNopBai = null;
        lanThi.Diem = null;
        lanThi.LyDoDinhChi = null;
        lanThi.SoLanRoiTab = 0; // đã hủy đình chỉ thì được tính lại số lần cảnh báo; lịch sử vẫn còn trong nhật ký
        lanThi.PhutBuThem += phutThem;
        // Đang chờ thí sinh vào lại: hiện "mất kết nối" nhưng không ghi thành sự kiện bất thường
        lanThi.MatKetNoi = true;
        lanThi.LanCuoiTinHieu = null;
        duThi.TrangThai = 1;
        duThi.ThoiGianNopBai = null;
        duThi.Diem = await _context.LanThis
            .Where(l => l.SinhVienDuThiId == duThi.Id && l.Id != lanThi.Id)
            .MaxAsync(l => l.Diem);
        GhiNhatKy(lanThi, LoaiNhatKy.ChoThiTiep, $"Cho thi tiếp, bù {phutThem} phút. Lý do: {lyDo}", now, nguoi);
        await _context.SaveChangesAsync();
        return (true, "Đã mở lại bài thi. Thí sinh vào lại từ trang lịch thi (nút \"Tiếp tục làm bài\")");
    }

    private Task<LanThi?> LayLuotKemLichAsync(int lanThiId) =>
        _context.LanThis
            .Include(l => l.SinhVienDuThi)!.ThenInclude(d => d!.LichThi)!.ThenInclude(l => l!.DeThi)
            .FirstOrDefaultAsync(l => l.Id == lanThiId);

    // Lượt còn đang làm; hết giờ thì nộp luôn và báo lại
    private async Task<(LanThi? LanThi, string? Loi)> LayLuotDangLamAsync(int lanThiId)
    {
        var lanThi = await LayLuotKemLichAsync(lanThiId);
        var duThi = lanThi?.SinhVienDuThi;
        if (duThi?.LichThi?.DeThi == null)
        {
            return (null, "Không tìm thấy lượt thi");
        }
        if (await DongNeuHetGioAsync(lanThi!, duThi, duThi.LichThi.DeThi, duThi.LichThi.ThoiGianKetThuc, DateTime.UtcNow) ||
            lanThi!.TrangThai != 0)
        {
            return (null, "Bài thi này đã đóng");
        }
        return (lanThi, null);
    }
}
