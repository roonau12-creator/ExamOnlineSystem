using ExamOnlineSystem.Business.Service.IService;
using ExamOnlineSystem.Data;
using ExamOnlineSystem.Models;
using ExamOnlineSystem.Models.ViewModels;
using ExamOnlineSystem.Utility;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineSystem.Business.Service;

// Làm bài thi: đề được sao chép sang CauHoiLanThi / DapAnLanThi khi bắt đầu nên sửa đề sau đó
// không ảnh hưởng bài đang làm. Bài làm lưu từng câu (BaiLam + DapAnDaChon), nộp bài thì
// chấm tự động phần trắc nghiệm; câu tự luận để giảng viên chấm.
public partial class LamBaiService : ILamBaiService
{
    // Cho phép lưu / nộp trễ vài giây so với giờ hết hạn (lệch đồng hồ, độ trễ mạng)
    private const int GiaySaiSo = 10;

    // Giới hạn độ dài một bài tự luận (chặn gửi dữ liệu quá lớn)
    private const int KyTuToiDaTuLuan = 20000;

    private readonly ApplicationDbContext _context;

    public LamBaiService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<(bool Success, string Message, int LanThiId, bool SaiMatKhau)> BatDauAsync(int sinhVienId,
        int lichThiId, string? matKhau, bool dongY, bool dongYCamera = false)
    {
        var duThi = await _context.SinhVienDuThis
            .Include(x => x.LichThi)!.ThenInclude(l => l!.DeThi)
            .FirstOrDefaultAsync(x => x.SinhVienId == sinhVienId && x.LichThiId == lichThiId);
        if (duThi?.LichThi?.DeThi == null)
        {
            return (false, "Bạn không có tên trong danh sách dự thi của kỳ thi này", 0, false);
        }

        var lichThi = duThi.LichThi;
        var deThi = lichThi.DeThi;
        var now = DateTime.UtcNow;
        var moLuc = DateTime.SpecifyKind(lichThi.ThoiGianBatDau, DateTimeKind.Utc);
        var dongLuc = DateTime.SpecifyKind(lichThi.ThoiGianKetThuc, DateTimeKind.Utc);

        if (lichThi.TinhTrang == TinhTrangLichThi.Nhap)
        {
            return (false, "Lịch thi chưa được công bố", 0, false);
        }
        if (lichThi.TinhTrang == TinhTrangLichThi.DaHuy)
        {
            return (false, $"Lịch thi đã bị hủy: {lichThi.LyDoHuy}", 0, false);
        }
        if (now < moLuc)
        {
            return (false, $"Chưa đến giờ thi. Bài thi mở lúc {moLuc.ToLocalTime():HH:mm dd/MM/yyyy}", 0, false);
        }
        if (!deThi.DaPhatHanh)
        {
            return (false, "Đề thi chưa được phát hành. Vui lòng báo giảng viên", 0, false);
        }

        // Đang làm dở -> tiếp tục đúng lượt đó (hết giờ thì nộp luôn, không mở lại)
        var dangLam = await _context.LanThis
            .Where(l => l.SinhVienDuThiId == duThi.Id && l.TrangThai == 0)
            .OrderByDescending(l => l.LanThu)
            .FirstOrDefaultAsync();
        if (dangLam != null)
        {
            if (await DongNeuHetGioAsync(dangLam, duThi, deThi, dongLuc, now))
            {
                return (false, "Lượt thi trước của bạn đã hết giờ và được nộp tự động", 0, false);
            }
            return (true, string.Empty, dangLam.Id, false);
        }
        if (now >= dongLuc)
        {
            return (false, $"Kỳ thi đã kết thúc lúc {dongLuc.ToLocalTime():HH:mm dd/MM/yyyy}", 0, false);
        }

        // Giới hạn số lượt thi; bị đình chỉ một lượt thì không được thi tiếp
        var cacLuot = await _context.LanThis
            .Where(l => l.SinhVienDuThiId == duThi.Id)
            .Select(l => l.TrangThai)
            .ToListAsync();
        var lyDoTuChoi = LyDoKhongDuocMoLuot(duThi, cacLuot, lichThi.SoLanThiToiDa);
        if (lyDoTuChoi != null)
        {
            return (false, lyDoTuChoi, 0, false);
        }

        // Điều kiện chỉ hỏi khi mở lượt mới (lượt đang làm dở đã qua kiểm tra này)
        if (!string.IsNullOrWhiteSpace(lichThi.NoiQuy) && !dongY)
        {
            return (false, "Bạn cần đọc và đồng ý với nội quy trước khi vào thi", 0, false);
        }
        if (lichThi.MatKhauThi != null && !string.Equals(matKhau?.Trim(), lichThi.MatKhauThi, StringComparison.Ordinal))
        {
            return (false, "Mật khẩu vào thi không đúng. Hãy hỏi giám thị tại phòng thi", 0, true);
        }

        if (lichThi.GiamSatWebcam && !dongYCamera)
        {
            return (false, "Kỳ thi này giám sát qua webcam: bạn cần đồng ý cho chụp ảnh trước khi vào thi", 0, false);
        }

        // ===== Sao chép đề cho lượt thi mới =====
        var cauTrongDe = await _context.CauHoiDeThis
            .Where(c => c.DeThiId == lichThi.DeThiId)
            .OrderBy(c => c.ThuTu).ThenBy(c => c.Id)
            .AsNoTracking()
            .ToListAsync();
        if (cauTrongDe.Count == 0)
        {
            return (false, "Đề thi chưa có câu hỏi nào. Vui lòng báo giảng viên", 0, false);
        }

        var cauHoiIds = cauTrongDe.Select(c => c.CauHoiId).Distinct().ToList();
        var cauHoiGoc = await _context.CauHois
            .Where(c => cauHoiIds.Contains(c.Id))
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id);
        var dapAnGoc = (await _context.DapAns
                .Where(d => cauHoiIds.Contains(d.CauHoiId))
                .AsNoTracking()
                .ToListAsync())
            .GroupBy(d => d.CauHoiId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Kỳ thi đặt số câu ít hơn đề: mỗi lượt rút ngẫu nhiên, vẫn theo thứ tự trong đề
        cauTrongDe = cauTrongDe.Where(c => cauHoiGoc.ContainsKey(c.CauHoiId)).ToList();
        if (lichThi.SoCauRieng is { } soCau && soCau < cauTrongDe.Count)
        {
            var duocChon = cauTrongDe.OrderBy(_ => Random.Shared.Next()).Take(soCau).Select(c => c.Id).ToHashSet();
            cauTrongDe = cauTrongDe.Where(c => duocChon.Contains(c.Id)).ToList();
        }
        // Đổi số câu hoặc tổng điểm thì điểm từng câu được quy đổi để cộng lại đúng tổng điểm của ca thi
        var diemCau = lichThi.SoCauRieng == null && lichThi.TongDiemRieng == null
            ? cauTrongDe.ToDictionary(c => c.Id, c => (decimal)c.Diem)
            : ChiaDiemCau(cauTrongDe, (decimal)lichThi.TongDiemThi(deThi));

        // Trộn câu: câu tự luận chỉ đổi chỗ với câu tự luận để đề kết hợp giữ nguyên bố cục
        if (lichThi.TronCauHoi)
        {
            cauTrongDe = TronTheoNhom(cauTrongDe, c => cauHoiGoc.GetValueOrDefault(c.CauHoiId)?.LoaiCauHoi == 2);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Nhiều yêu cầu bắt đầu cùng lúc đều có thể đã qua các kiểm tra ở trên. Khóa dòng dự thi để
        // chúng xếp hàng, rồi kiểm tra lại trên dữ liệu mới nhất trước khi mở lượt.
        await _context.SinhVienDuThis
            .Where(d => d.Id == duThi.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.TrangThai, d => d.TrangThai));
        await _context.Entry(duThi).ReloadAsync();
        var luotMoiNhat = await _context.LanThis
            .Where(l => l.SinhVienDuThiId == duThi.Id)
            .Select(l => new { l.Id, l.LanThu, l.TrangThai })
            .ToListAsync();
        var vuaMo = luotMoiNhat.Where(l => l.TrangThai == 0).MaxBy(l => l.LanThu);
        if (vuaMo != null)
        {
            return (true, string.Empty, vuaMo.Id, false); // yêu cầu trùng: vào lượt vừa được mở
        }
        lyDoTuChoi = LyDoKhongDuocMoLuot(duThi, luotMoiNhat.Select(l => l.TrangThai).ToList(), lichThi.SoLanThiToiDa);
        if (lyDoTuChoi != null)
        {
            return (false, lyDoTuChoi, 0, false);
        }
        var lanThuCuoi = luotMoiNhat.Select(l => l.LanThu).DefaultIfEmpty(0).Max();

        var lanThi = new LanThi
        {
            SinhVienDuThiId = duThi.Id,
            LanThu = lanThuCuoi + 1,
            ThoiGianBatDau = now,
            TrangThai = 0
        };
        _context.LanThis.Add(lanThi);
        GhiNhatKy(lanThi, LoaiNhatKy.VaoThi, $"Bắt đầu lượt thi {lanThi.LanThu}", now);
        if (lichThi.GiamSatWebcam)
        {
            GhiNhatKy(lanThi, LoaiNhatKy.DongYCamera, "Đồng ý cho chụp ảnh qua webcam trong lúc thi", now);
        }

        var thuTu = 0;
        foreach (var c in cauTrongDe)
        {
            if (!cauHoiGoc.TryGetValue(c.CauHoiId, out var goc))
            {
                continue; // câu hỏi đã bị xóa khỏi ngân hàng
            }

            thuTu++;
            var cauSnapshot = new CauHoiLanThi
            {
                LanThi = lanThi,
                CauHoiGocId = goc.Id,
                NoiDung = goc.NoiDung,
                LoaiCauHoi = (short)goc.LoaiCauHoi,
                Diem = diemCau[c.Id],
                ThuTu = thuTu
            };
            _context.CauHoiLanThis.Add(cauSnapshot);

            if (goc.LoaiCauHoi == 2)
            {
                continue; // tự luận không có đáp án sẵn
            }

            // Giữ đúng thứ tự đáp án của đề (đề có thể đã trộn đáp án)
            var theoDe = ThuTuDapAnHelper.SapXep(dapAnGoc.GetValueOrDefault(goc.Id) ?? new List<DapAn>(), c.ThuTuDapAn);
            // Câu đúng/sai luôn giữ thứ tự "Đúng" rồi "Sai"
            if (lichThi.TronDapAn && goc.LoaiCauHoi == 1)
            {
                theoDe = theoDe.OrderBy(_ => Random.Shared.Next()).ToList();
            }
            for (var i = 0; i < theoDe.Count; i++)
            {
                _context.DapAnLanThis.Add(new DapAnLanThi
                {
                    CauHoiLanThi = cauSnapshot,
                    DapAnGocId = theoDe[i].Id,
                    NoiDung = theoDe[i].NoiDung,
                    LaDapAnDung = theoDe[i].DapAnDung,
                    ThuTu = i + 1
                });
            }
        }

        duThi.TrangThai = 1;
        duThi.ThoiGianBatDau ??= now;
        duThi.ThoiGianNopBai = null;

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            // Lưới an toàn: nếu chỉ mục LanThu duy nhất chặn một lượt trùng thì quay về lượt đã mở
            // thay vì báo lỗi giữa giờ thi.
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            var daMo = await _context.LanThis
                .Where(l => l.SinhVienDuThiId == duThi.Id && l.TrangThai == 0)
                .OrderByDescending(l => l.LanThu)
                .Select(l => (int?)l.Id)
                .FirstOrDefaultAsync();
            return daMo == null
                ? (false, "Không mở được đề thi. Vui lòng thử lại hoặc báo giảng viên", 0, false)
                : (true, string.Empty, daMo.Value, false);
        }
        return (true, string.Empty, lanThi.Id, false);
    }

    public async Task<LamBaiVM?> GetBaiLamAsync(int sinhVienId, int lanThiId)
    {
        var bo = await LayLanThiAsync(sinhVienId, lanThiId);
        if (bo == null)
        {
            return null;
        }
        var (lanThi, duThi, lichThi, deThi) = bo.Value;
        var now = DateTime.UtcNow;
        await DongNeuHetGioAsync(lanThi, duThi, deThi, DateTime.SpecifyKind(lichThi.ThoiGianKetThuc, DateTimeKind.Utc), now);

        var sinhVien = await _context.SinhViens
            .Where(s => s.Id == sinhVienId)
            .Select(s => new { s.MaSinhVien, s.HoTen, MaLop = s.Lop != null ? s.Lop.MaLop : "" })
            .AsNoTracking()
            .FirstOrDefaultAsync();

        var vm = new LamBaiVM
        {
            LanThiId = lanThi.Id,
            LanThu = lanThi.LanThu,
            SoLanThi = await _context.LanThis.CountAsync(l => l.SinhVienDuThiId == duThi.Id),
            LichThiId = lichThi.Id,
            TenLichThi = lichThi.TenLichThi,
            TenMonHoc = await _context.MonHocs.Where(m => m.Id == deThi.MonHocId).Select(m => m.TenMonHoc).FirstOrDefaultAsync() ?? "",
            MaDeThi = deThi.MaDeThi,
            TenDeThi = deThi.TenDeThi,
            TenGiaoVien = await _context.GiaoViens.Where(g => g.Id == lichThi.GiaoVienId).Select(g => g.HoTen).FirstOrDefaultAsync() ?? "",
            MaSinhVien = sinhVien?.MaSinhVien ?? "",
            HoTen = sinhVien?.HoTen ?? "",
            MaLop = sinhVien?.MaLop ?? "",
            ThoiLuong = lichThi.ThoiLuongThi(deThi),
            TongDiem = lichThi.TongDiemThi(deThi),
            TrangThai = lanThi.TrangThai,
            KiemTraRoiTab = lichThi.KiemTraRoiTab,
            SoLanCanhBaoRoiTab = lichThi.SoLanCanhBaoRoiTab,
            SoLanRoiTab = lanThi.SoLanRoiTab,
            ChanSaoChep = lichThi.ChanSaoChep,
            YeuCauToanManHinh = lichThi.YeuCauToanManHinh,
            GiamSatWebcam = lichThi.GiamSatWebcam,
            PhutChupAnh = Math.Max(lichThi.PhutChupAnh, 1),
            PhutBuThem = lanThi.PhutBuThem,
            ThoiGianBatDau = DateTime.SpecifyKind(lanThi.ThoiGianBatDau, DateTimeKind.Utc),
            LichThiKetThuc = DateTime.SpecifyKind(lichThi.ThoiGianKetThuc, DateTimeKind.Utc),
            HetHan = HetHan(lanThi, lichThi.ThoiLuongThi(deThi), DateTime.SpecifyKind(lichThi.ThoiGianKetThuc, DateTimeKind.Utc))
        };

        // Đáp án đúng KHÔNG ra khỏi tầng này: chỉ dùng để biết câu có nhiều đáp án đúng hay không
        vm.CauHois = await _context.CauHoiLanThis
            .Where(c => c.LanThiId == lanThi.Id)
            .OrderBy(c => c.ThuTu)
            .Select(c => new CauLamBaiVM
            {
                CauHoiLanThiId = c.Id,
                ThuTu = c.ThuTu,
                NoiDung = c.NoiDung,
                LoaiCauHoi = c.LoaiCauHoi,
                Diem = c.Diem,
                CoHinhAnh = c.CauHoiGoc!.HinhAnh != null,
                ChonNhieu = _context.DapAnLanThis.Count(d => d.CauHoiLanThiId == c.Id && d.LaDapAnDung) > 1,
                NoiDungTraLoi = _context.BaiLams
                    .Where(b => b.CauHoiLanThiId == c.Id)
                    .Select(b => b.NoiDungTraLoi)
                    .FirstOrDefault(),
                DapAns = _context.DapAnLanThis
                    .Where(d => d.CauHoiLanThiId == c.Id)
                    .OrderBy(d => d.ThuTu)
                    .Select(d => new DapAnLamBaiVM
                    {
                        Id = d.Id,
                        ThuTu = d.ThuTu,
                        NoiDung = d.NoiDung,
                        DaChon = _context.DapAnDaChons.Any(x => x.DapAnLanThiId == d.Id && x.BaiLam!.LanThiId == lanThi.Id)
                    })
                    .ToList()
            })
            .AsNoTracking()
            .ToListAsync();

        return vm;
    }

    public async Task<(bool Success, string Message, int SoCauDaLam)> LuuCauAsync(int sinhVienId, int lanThiId,
        int cauHoiLanThiId, List<int> dapAnLanThiIds, string? noiDungTraLoi)
    {
        // Khóa lượt thi trong suốt lần lưu: hai tab / hai thiết bị gửi cùng lúc sẽ xếp hàng,
        // không cùng thêm một dòng bài làm
        await using var giaoDich = await _context.Database.BeginTransactionAsync();
        if (!await KhoaLanThiAsync(lanThiId, sinhVienId))
        {
            return (false, "Không tìm thấy lượt thi của bạn", 0);
        }
        var ketQua = await LuuCauDaKhoaAsync(sinhVienId, lanThiId, cauHoiLanThiId, dapAnLanThiIds, noiDungTraLoi);
        // Commit cả khi bị từ chối: có thể bài vừa được nộp tự động vì hết giờ
        await giaoDich.CommitAsync();
        return ketQua;
    }

    private async Task<(bool Success, string Message, int SoCauDaLam)> LuuCauDaKhoaAsync(int sinhVienId, int lanThiId,
        int cauHoiLanThiId, List<int> dapAnLanThiIds, string? noiDungTraLoi)
    {
        var bo = await LayLanThiAsync(sinhVienId, lanThiId);
        if (bo == null)
        {
            return (false, "Không tìm thấy lượt thi của bạn", 0);
        }
        var (lanThi, duThi, lichThi, deThi) = bo.Value;
        var now = DateTime.UtcNow;
        var dongLuc = DateTime.SpecifyKind(lichThi.ThoiGianKetThuc, DateTimeKind.Utc);

        if (await DongNeuHetGioAsync(lanThi, duThi, deThi, dongLuc, now))
        {
            return (false, "Đã hết giờ làm bài, bài của bạn được nộp tự động", await DemCauDaLamAsync(lanThi.Id));
        }
        if (lanThi.TrangThai != 0)
        {
            return (false, "Bài thi đã nộp nên không lưu được nữa", await DemCauDaLamAsync(lanThi.Id));
        }

        var cauHoi = await _context.CauHoiLanThis
            .FirstOrDefaultAsync(c => c.Id == cauHoiLanThiId && c.LanThiId == lanThi.Id);
        if (cauHoi == null)
        {
            return (false, "Câu hỏi không thuộc bài thi này", await DemCauDaLamAsync(lanThi.Id));
        }

        var baiLam = await _context.BaiLams
            .FirstOrDefaultAsync(b => b.LanThiId == lanThi.Id && b.CauHoiLanThiId == cauHoi.Id);
        if (baiLam == null)
        {
            baiLam = new BaiLam { LanThiId = lanThi.Id, CauHoiLanThiId = cauHoi.Id };
            _context.BaiLams.Add(baiLam);
        }
        baiLam.NgayCapNhat = now;

        if (cauHoi.LoaiCauHoi == 2)
        {
            var noiDung = noiDungTraLoi?.Trim();
            if (noiDung != null && noiDung.Length > KyTuToiDaTuLuan)
            {
                return (false, $"Bài tự luận của một câu tối đa {KyTuToiDaTuLuan:N0} ký tự", await DemCauDaLamAsync(lanThi.Id));
            }
            var moi = string.IsNullOrEmpty(noiDung) ? null : noiDung;
            if (moi != baiLam.NoiDungTraLoi)
            {
                await GhiSuaTuLuanAsync(lanThi, cauHoi.ThuTu, moi?.Length ?? 0, now);
            }
            baiLam.NoiDungTraLoi = moi;
        }
        else
        {
            // Chỉ nhận đáp án thuộc đúng câu này; danh sách rỗng = sinh viên bỏ chọn
            var hopLe = await _context.DapAnLanThis
                .Where(d => d.CauHoiLanThiId == cauHoi.Id && dapAnLanThiIds.Contains(d.Id))
                .Select(d => d.Id)
                .ToListAsync();
            if (dapAnLanThiIds.Count > 0 && hopLe.Count == 0)
            {
                // Dữ liệu gửi lên sai: không ghi gì để không xóa mất lựa chọn đang có
                return (false, "Đáp án không thuộc câu hỏi này", await DemCauDaLamAsync(lanThi.Id));
            }

            // Câu chỉ có một đáp án đúng thì chỉ giữ một lựa chọn
            var soDapAnDung = await _context.DapAnLanThis.CountAsync(d => d.CauHoiLanThiId == cauHoi.Id && d.LaDapAnDung);
            if (soDapAnDung <= 1 && hopLe.Count > 1)
            {
                hopLe = hopLe.Take(1).ToList();
            }

            await _context.SaveChangesAsync(); // cần BaiLam.Id trước khi ghi đáp án đã chọn

            var daChon = await _context.DapAnDaChons.Where(x => x.BaiLamId == baiLam.Id).ToListAsync();
            _context.DapAnDaChons.RemoveRange(daChon.Where(x => !hopLe.Contains(x.DapAnLanThiId)));
            foreach (var id in hopLe.Where(id => daChon.All(x => x.DapAnLanThiId != id)))
            {
                _context.DapAnDaChons.Add(new DapAnDaChon { BaiLamId = baiLam.Id, DapAnLanThiId = id });
            }
            // Nhật ký chỉ ghi thao tác, không ghi đáp án nào được chọn (người coi thi không được xem bài làm)
            if (!hopLe.ToHashSet().SetEquals(daChon.Select(x => x.DapAnLanThiId)))
            {
                var viec = daChon.Count == 0 ? "Trả lời" : hopLe.Count == 0 ? "Bỏ chọn" : "Đổi câu trả lời";
                GhiNhatKy(lanThi, LoaiNhatKy.TraLoi, $"{viec} câu {cauHoi.ThuTu}", now);
            }
        }

        await _context.SaveChangesAsync();
        return (true, string.Empty, await DemCauDaLamAsync(lanThi.Id));
    }

    public async Task<(bool Success, string Message)> NopBaiAsync(int sinhVienId, int lanThiId, bool tuDong)
    {
        var bo = await LayLanThiAsync(sinhVienId, lanThiId);
        if (bo == null)
        {
            return (false, "Không tìm thấy lượt thi của bạn");
        }
        var (lanThi, duThi, lichThi, deThi) = bo.Value;
        var now = DateTime.UtcNow;
        var dongLuc = DateTime.SpecifyKind(lichThi.ThoiGianKetThuc, DateTimeKind.Utc);

        if (lanThi.TrangThai != 0)
        {
            return (true, "Bài thi của bạn đã được nộp trước đó");
        }
        if (await DongNeuHetGioAsync(lanThi, duThi, deThi, dongLuc, now))
        {
            return (true, "Đã hết giờ làm bài, bài của bạn được nộp tự động");
        }

        if (tuDong && HetHan(lanThi, lichThi.ThoiLuongThi(deThi), dongLuc) - now > TimeSpan.FromSeconds(20))
        {
            return (false, "Bạn vẫn còn giờ làm bài, hãy tiếp tục");
        }

        await ChamVaDongAsync(lanThi, duThi, deThi, tuDong ? 2 : 1, now);
        return (true, tuDong ? "Đã hết giờ, bài của bạn được nộp tự động" : "Nộp bài thành công");
    }

    public async Task<(bool Success, string Message, bool DinhChi, int ConLai)> GhiNhanRoiTabAsync(int sinhVienId,
        int lanThiId)
    {
        var bo = await LayLanThiAsync(sinhVienId, lanThiId);
        if (bo == null)
        {
            return (false, "Không tìm thấy lượt thi của bạn", false, 0);
        }
        var (lanThi, duThi, lichThi, deThi) = bo.Value;
        var now = DateTime.UtcNow;
        var dongLuc = DateTime.SpecifyKind(lichThi.ThoiGianKetThuc, DateTimeKind.Utc);

        // DinhChi = true nghĩa là trang làm bài phải khóa lại (bài đã đóng)
        if (lanThi.TrangThai != 0)
        {
            return (true, "Bài thi của bạn đã được đóng trước đó", true, 0);
        }
        if (await DongNeuHetGioAsync(lanThi, duThi, deThi, dongLuc, now))
        {
            return (true, "Đã hết giờ làm bài, bài của bạn được nộp tự động", true, 0);
        }
        if (!lichThi.KiemTraRoiTab)
        {
            return (true, string.Empty, false, 0);
        }

        lanThi.SoLanRoiTab++;
        GhiNhatKy(lanThi, LoaiNhatKy.RoiTab, $"Mở hoặc chuyển sang tab, cửa sổ khác (lần {lanThi.SoLanRoiTab})", now);
        if (lanThi.SoLanRoiTab > lichThi.SoLanCanhBaoRoiTab)
        {
            await ChamVaDongAsync(lanThi, duThi, deThi, QuyTacLuotThi.LanThiBiDinhChi, now,
                "Mở hoặc chuyển sang tab khác trong lúc làm bài quá số lần cho phép");
            return (true, "Bạn đã bị đình chỉ thi do mở tab khác trong lúc làm bài", true, 0);
        }

        await _context.SaveChangesAsync();
        var conLai = lichThi.SoLanCanhBaoRoiTab - lanThi.SoLanRoiTab;
        return (true, $"Bạn đã rời trang làm bài {lanThi.SoLanRoiTab} lần. " + (conLai > 0
            ? $"Còn được cảnh báo {conLai} lần nữa."
            : "Lần tiếp theo bạn sẽ bị đình chỉ thi."), false, conLai);
    }

    public async Task<List<int>> GetBaiHetGioAsync()
    {
        var now = DateTime.UtcNow;
        var dangMo = await _context.LanThis
            .Where(l => l.TrangThai == 0)
            .Select(l => new
            {
                l.Id,
                l.ThoiGianBatDau,
                ThoiLuong = l.SinhVienDuThi!.LichThi!.ThoiLuongRieng ?? l.SinhVienDuThi.LichThi.DeThi!.ThoiLuong,
                DongLuc = l.SinhVienDuThi!.LichThi!.ThoiGianKetThuc,
                l.PhutBuThem
            })
            .AsNoTracking()
            .ToListAsync();
        return dangMo
            .Where(x => now > QuyTacLuotThi.HanNop(x.ThoiGianBatDau, x.ThoiLuong, x.DongLuc, x.PhutBuThem).AddSeconds(GiaySaiSo))
            .Select(x => x.Id)
            .ToList();
    }

    public async Task<bool> DongBaiHetGioAsync(int lanThiId)
    {
        var lanThi = await _context.LanThis
            .Include(l => l.SinhVienDuThi)!.ThenInclude(d => d!.LichThi)!.ThenInclude(l => l!.DeThi)
            .FirstOrDefaultAsync(l => l.Id == lanThiId);
        var duThi = lanThi?.SinhVienDuThi;
        if (duThi?.LichThi?.DeThi == null)
        {
            return false;
        }
        return await DongNeuHetGioAsync(lanThi!, duThi, duThi.LichThi.DeThi,
            DateTime.SpecifyKind(duThi.LichThi.ThoiGianKetThuc, DateTimeKind.Utc), DateTime.UtcNow);
    }

    public async Task<KetQuaLamBaiVM?> GetKetQuaAsync(int sinhVienId, int lanThiId)
    {
        var bo = await LayLanThiAsync(sinhVienId, lanThiId);
        if (bo == null)
        {
            return null;
        }
        var (lanThi, duThi, lichThi, deThi) = bo.Value;
        await DongNeuHetGioAsync(lanThi, duThi, deThi, DateTime.SpecifyKind(lichThi.ThoiGianKetThuc, DateTimeKind.Utc), DateTime.UtcNow);
        if (lanThi.TrangThai == 0)
        {
            return null; // vẫn đang làm bài
        }

        return new KetQuaLamBaiVM
        {
            LanThiId = lanThi.Id,
            LanThu = lanThi.LanThu,
            LichThiId = lichThi.Id,
            TenLichThi = lichThi.TenLichThi,
            TenMonHoc = await _context.MonHocs.Where(m => m.Id == deThi.MonHocId).Select(m => m.TenMonHoc).FirstOrDefaultAsync() ?? "",
            MaDeThi = deThi.MaDeThi,
            TenDeThi = deThi.TenDeThi,
            MaSinhVien = await _context.SinhViens.Where(s => s.Id == sinhVienId).Select(s => s.MaSinhVien).FirstOrDefaultAsync() ?? "",
            HoTen = await _context.SinhViens.Where(s => s.Id == sinhVienId).Select(s => s.HoTen).FirstOrDefaultAsync() ?? "",
            TrangThai = lanThi.TrangThai,
            LyDoDinhChi = lanThi.LyDoDinhChi,
            DiemDat = lichThi.DiemDat,
            SoLuotConLai = await SoLuotConLaiAsync(duThi, lichThi),
            ThoiGianBatDau = DateTime.SpecifyKind(lanThi.ThoiGianBatDau, DateTimeKind.Utc),
            ThoiGianNopBai = lanThi.ThoiGianNopBai.HasValue
                ? DateTime.SpecifyKind(lanThi.ThoiGianNopBai.Value, DateTimeKind.Utc)
                : null,
            ThoiLuong = lichThi.ThoiLuongThi(deThi),
            TongDiem = lichThi.TongDiemThi(deThi),
            SoCau = await _context.CauHoiLanThis.CountAsync(c => c.LanThiId == lanThi.Id),
            SoCauDaLam = await DemCauDaLamAsync(lanThi.Id),
            SoCauTuLuan = await _context.CauHoiLanThis.CountAsync(c => c.LanThiId == lanThi.Id && c.LoaiCauHoi == 2),
            DaCongBo = lichThi.NgayXacNhanKetQua != null,
            Diem = lichThi.NgayXacNhanKetQua != null ? lanThi.Diem : null
        };
    }

    public async Task<string?> GetTenFileHinhAnhAsync(int sinhVienId, int cauHoiLanThiId)
    {
        return await _context.CauHoiLanThis
            .Where(c => c.Id == cauHoiLanThiId && c.LanThi!.SinhVienDuThi!.SinhVienId == sinhVienId)
            .Select(c => c.CauHoiGoc!.HinhAnh)
            .FirstOrDefaultAsync();
    }

    // ===== Dùng chung =====

    // Khóa dòng lượt thi tới hết giao dịch hiện tại (UPDATE không đổi giá trị).
    // Trả về false nếu không có lượt thi, hoặc lượt thi không phải của sinh viên được chỉ định.
    private async Task<bool> KhoaLanThiAsync(int lanThiId, int? sinhVienId = null)
    {
        var luot = _context.LanThis.Where(l => l.Id == lanThiId);
        if (sinhVienId != null)
        {
            luot = luot.Where(l => l.SinhVienDuThi!.SinhVienId == sinhVienId);
        }
        return await luot.ExecuteUpdateAsync(s => s.SetProperty(l => l.TrangThai, l => l.TrangThai)) > 0;
    }

    // Lý do không được mở lượt mới; null = được mở
    private static string? LyDoKhongDuocMoLuot(SinhVienDuThi duThi, List<int> trangThaiCacLuot, int soLanToiDa)
    {
        if (trangThaiCacLuot.Contains(QuyTacLuotThi.LanThiBiDinhChi))
        {
            return "Bạn đã bị đình chỉ thi do vi phạm quy chế trong lúc làm bài";
        }
        if (QuyTacLuotThi.ConDuocThi(duThi.TrangThai, trangThaiCacLuot.Count, false, soLanToiDa))
        {
            return null;
        }
        return soLanToiDa > 1
            ? $"Bạn đã dùng hết {soLanToiDa} lượt thi của kỳ thi này"
            : "Bạn đã nộp bài cho kỳ thi này";
    }

    // Số lượt còn được mở thêm; bị đình chỉ thì không còn lượt nào
    private async Task<int> SoLuotConLaiAsync(SinhVienDuThi duThi, LichThi lichThi)
    {
        var cacLuot = await _context.LanThis
            .Where(l => l.SinhVienDuThiId == duThi.Id)
            .Select(l => l.TrangThai)
            .ToListAsync();
        return cacLuot.Contains(QuyTacLuotThi.LanThiBiDinhChi)
            ? 0
            : QuyTacLuotThi.SoLuotConLai(duThi.TrangThai, cacLuot.Count(t => t != 0), lichThi.SoLanThiToiDa);
    }

    // Chia tổng điểm cho các câu theo tỷ lệ điểm trong đề, làm tròn mà tổng vẫn khớp
    private static Dictionary<int, decimal> ChiaDiemCau(List<CauHoiDeThi> cacCau, decimal tong) =>
        cacCau.Zip(ChiaDiem.TheoTrongSo(cacCau.Select(c => (decimal)c.Diem).ToList(), tong))
            .ToDictionary(x => x.First.Id, x => x.Second);

    // Trộn ngẫu nhiên, mỗi phần tử chỉ đổi chỗ với phần tử cùng nhóm
    private static List<T> TronTheoNhom<T>(List<T> ds, Func<T, bool> nhom)
    {
        var hangDoi = ds.GroupBy(nhom)
            .ToDictionary(g => g.Key, g => new Queue<T>(g.OrderBy(_ => Random.Shared.Next())));
        return ds.Select(x => hangDoi[nhom(x)].Dequeue()).ToList();
    }


    // Lượt thi của chính sinh viên kèm lịch thi và đề thi (có theo dõi để cập nhật được)
    private async Task<(LanThi LanThi, SinhVienDuThi DuThi, LichThi LichThi, DeThi DeThi)?> LayLanThiAsync(int sinhVienId, int lanThiId)
    {
        var lanThi = await _context.LanThis
            .Include(l => l.SinhVienDuThi)!.ThenInclude(d => d!.LichThi)!.ThenInclude(l => l!.DeThi)
            .FirstOrDefaultAsync(l => l.Id == lanThiId);
        var duThi = lanThi?.SinhVienDuThi;
        if (duThi?.SinhVienId != sinhVienId || duThi.LichThi?.DeThi == null)
        {
            return null;
        }
        return (lanThi!, duThi, duThi.LichThi, duThi.LichThi.DeThi);
    }

    // Giờ phải nộp của một lượt thi
    private static DateTime HetHan(LanThi lanThi, int thoiLuong, DateTime dongLuc) =>
        QuyTacLuotThi.HanNop(lanThi.ThoiGianBatDau, thoiLuong, dongLuc, lanThi.PhutBuThem);

    // Hết giờ mà lượt thi còn mở -> nộp và chấm tự động. Trả về true nếu vừa đóng lượt thi.
    private async Task<bool> DongNeuHetGioAsync(LanThi lanThi, SinhVienDuThi duThi, DeThi deThi, DateTime dongLuc, DateTime now)
    {
        // duThi.LichThi luôn được nạp kèm lượt thi (xem LayLanThiAsync và BatDauAsync)
        var thoiLuong = duThi.LichThi!.ThoiLuongThi(deThi);
        if (lanThi.TrangThai != 0 || now <= HetHan(lanThi, thoiLuong, dongLuc).AddSeconds(GiaySaiSo))
        {
            return false;
        }
        await ChamVaDongAsync(lanThi, duThi, deThi, 2, HetHan(lanThi, thoiLuong, dongLuc));
        return true;
    }

    // Chấm tự động phần trắc nghiệm rồi đóng lượt thi.
    // trangThai: 1 = sinh viên tự nộp, 2 = hết giờ, 3 = bị đình chỉ. Còn câu tự luận chờ chấm thì chưa có
    // điểm tổng, nhưng điểm từng câu trắc nghiệm vẫn được ghi lại.
    private async Task ChamVaDongAsync(LanThi lanThi, SinhVienDuThi duThi, DeThi deThi, int trangThai, DateTime thoiDiemNop,
        string? lyDoDinhChi = null, string? nguoiDinhChi = null)
    {
        // Khóa lượt thi trước khi đọc bài làm (cùng thứ tự khóa với LuuCauAsync để không chặn chéo nhau):
        // câu đang lưu dở được ghi xong rồi mới chấm. Đang ở trong giao dịch của nơi gọi thì dùng chung.
        await using var giaoDich = _context.Database.CurrentTransaction == null
            ? await _context.Database.BeginTransactionAsync()
            : null;
        await KhoaLanThiAsync(lanThi.Id);

        var cauHois = await _context.CauHoiLanThis
            .Where(c => c.LanThiId == lanThi.Id)
            .ToListAsync();
        var dapAnDung = await _context.DapAnLanThis
            .Where(d => d.CauHoiLanThi!.LanThiId == lanThi.Id && d.LaDapAnDung)
            .Select(d => new { d.CauHoiLanThiId, d.Id })
            .ToListAsync();
        var baiLams = await _context.BaiLams
            .Where(b => b.LanThiId == lanThi.Id)
            .ToListAsync();
        var daChon = await _context.DapAnDaChons
            .Where(x => x.BaiLam!.LanThiId == lanThi.Id)
            .Select(x => new { x.BaiLamId, x.DapAnLanThiId })
            .ToListAsync();

        var tungPhan = duThi.LichThi!.TinhDiemTungPhan;
        foreach (var cauHoi in cauHois.Where(c => c.LoaiCauHoi != 2)) // câu tự luận chờ giám khảo chấm
        {
            var dung = dapAnDung.Where(d => d.CauHoiLanThiId == cauHoi.Id).Select(d => d.Id).ToHashSet();
            var baiLam = baiLams.FirstOrDefault(b => b.CauHoiLanThiId == cauHoi.Id);
            if (baiLam == null)
            {
                continue; // bỏ trống: 0 điểm
            }
            var chon = daChon.Where(x => x.BaiLamId == baiLam.Id).Select(x => x.DapAnLanThiId).ToHashSet();
            baiLam.Diem = QuyTacChamDiem.DiemTracNghiem(cauHoi.Diem, dung, chon, tungPhan);
            baiLam.NgayCapNhat = thoiDiemNop;
        }

        lanThi.TrangThai = trangThai;
        lanThi.ThoiGianNopBai = thoiDiemNop;
        lanThi.MatKetNoi = false;
        if (trangThai == QuyTacLuotThi.LanThiBiDinhChi)
        {
            lanThi.LyDoDinhChi = lyDoDinhChi;
            GhiNhatKy(lanThi, LoaiNhatKy.DinhChi, $"Đình chỉ thi: {lyDoDinhChi}", thoiDiemNop, nguoiDinhChi);
        }
        else
        {
            GhiNhatKy(lanThi, trangThai == 2 ? LoaiNhatKy.HetGio : LoaiNhatKy.NopBai,
                trangThai == 2 ? "Hết giờ, bài được nộp tự động" : "Nộp bài", thoiDiemNop);
        }
        // Còn câu tự luận đã trả lời thì chưa có điểm tổng
        lanThi.Diem = QuyTacChamDiem.TongDiem(cauHois.Select(c =>
        {
            var baiLam = baiLams.FirstOrDefault(b => b.CauHoiLanThiId == c.Id);
            return (c.LoaiCauHoi == 2, !string.IsNullOrEmpty(baiLam?.NoiDungTraLoi), baiLam?.Diem);
        }));

        duThi.TrangThai = 2;
        duThi.ThoiGianNopBai = thoiDiemNop;
        // Điểm chính thức là điểm cao nhất trong các lượt đã có điểm
        var diemLuotKhac = await _context.LanThis
            .Where(l => l.SinhVienDuThiId == duThi.Id && l.Id != lanThi.Id)
            .MaxAsync(l => l.Diem);
        duThi.Diem = new[] { diemLuotKhac, lanThi.Diem }.Max();

        await _context.SaveChangesAsync();
        if (giaoDich != null)
        {
            await giaoDich.CommitAsync();
        }
    }

    // Số câu đã trả lời: tự luận có nội dung, trắc nghiệm có ít nhất một đáp án được chọn
    private async Task<int> DemCauDaLamAsync(int lanThiId)
    {
        return await _context.BaiLams
            .CountAsync(b => b.LanThiId == lanThiId &&
                             (b.CauHoiLanThi!.LoaiCauHoi == 2
                                 ? b.NoiDungTraLoi != null && b.NoiDungTraLoi != ""
                                 : _context.DapAnDaChons.Any(x => x.BaiLamId == b.Id)));
    }
}
