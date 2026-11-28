using ExamOnlineSystem.Models;
using Microsoft.Extensions.Options;

namespace ExamOnlineSystem.Business.Service;

// Từ SoLuong lần trong SoGiay giây thì cảnh báo
public class NguongCanhBao
{
    public int SoLuong { get; set; }
    public int SoGiay { get; set; }
}

// Đổi được trong appsettings.json, mục "GiamSatIp"
public class GiamSatIpOptions
{
    public NguongCanhBao QuaNhieuRequest { get; set; } = new() { SoLuong = 100, SoGiay = 60 };
    public NguongCanhBao QuetDuongDan { get; set; } = new() { SoLuong = 20, SoGiay = 300 };
    public NguongCanhBao DoMatKhau { get; set; } = new() { SoLuong = 5, SoGiay = 900 };

    public NguongCanhBao Nguong(LoaiCanhBaoIp loai) => loai switch
    {
        LoaiCanhBaoIp.QuetDuongDan => QuetDuongDan,
        LoaiCanhBaoIp.DoMatKhau => DoMatKhau,
        _ => QuaNhieuRequest
    };
}

// Đếm số request / lỗi của từng IP trong khoảng trượt, giữ trong bộ nhớ (đăng ký Singleton) nên không
// ghi database ở mỗi request. Bộ đếm mất khi khởi động lại và chỉ đúng khi website chạy trên một máy chủ.
public class GiamSatIpTracker
{
    // Số lần đếm được trong cùng một giây
    private class Nhom
    {
        public long Giay;
        public int SoLan;
    }

    private class TheoDoi
    {
        public readonly Queue<Nhom> Nhoms = new();
        public Nhom? MoiNhat;
        public int Tong;
        public CanhBaoIp? Dot;   // đợt cảnh báo gần nhất
        public bool ChuaLuu;
    }

    private readonly GiamSatIpOptions _options;
    private readonly Dictionary<(string Ip, LoaiCanhBaoIp Loai), TheoDoi> _ds = new();
    private readonly object _khoa = new();

    public GiamSatIpTracker(IOptions<GiamSatIpOptions> options)
    {
        _options = options.Value;
    }

    public void GhiNhan(string ip, LoaiCanhBaoIp loai)
    {
        var nguong = _options.Nguong(loai);
        lock (_khoa)
        {
            var bayGio = DateTime.UtcNow;
            var giay = bayGio.Ticks / TimeSpan.TicksPerSecond;

            if (!_ds.TryGetValue((ip, loai), out var t))
            {
                _ds[(ip, loai)] = t = new TheoDoi();
            }

            if (t.MoiNhat == null || t.MoiNhat.Giay < giay)
            {
                t.MoiNhat = new Nhom { Giay = giay };
                t.Nhoms.Enqueue(t.MoiNhat);
            }
            t.MoiNhat.SoLan++;
            t.Tong++;

            // Bỏ các giây đã trượt ra khỏi khoảng đếm
            while (t.Nhoms.Peek().Giay <= giay - nguong.SoGiay)
            {
                t.Tong -= t.Nhoms.Dequeue().SoLan;
            }

            if (t.Tong < nguong.SoLuong)
            {
                return;
            }

            if (t.Dot == null || (bayGio - t.Dot.LanCuoi).TotalSeconds > nguong.SoGiay)
            {
                t.Dot = new CanhBaoIp { IpAddress = ip, Loai = loai, BatDau = bayGio, SoGiay = nguong.SoGiay };
            }
            t.Dot.LanCuoi = bayGio;
            t.Dot.CaoNhat = Math.Max(t.Dot.CaoNhat, t.Tong);
            t.ChuaLuu = true;
        }
    }

    // Bản sao các đợt cảnh báo có thay đổi từ lần lấy trước; đồng thời bỏ các bộ đếm đã nguội
    public List<CanhBaoIp> LayCanhBaoChuaLuu()
    {
        lock (_khoa)
        {
            var giay = DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond;
            var ketQua = new List<CanhBaoIp>();
            foreach (var (khoa, t) in _ds)
            {
                if (t.ChuaLuu)
                {
                    var d = t.Dot!;
                    ketQua.Add(new CanhBaoIp
                    {
                        IpAddress = d.IpAddress, Loai = d.Loai, BatDau = d.BatDau, LanCuoi = d.LanCuoi,
                        CaoNhat = d.CaoNhat, SoGiay = d.SoGiay
                    });
                    t.ChuaLuu = false;
                }
                // Dictionary của .NET cho phép xóa trong lúc đang duyệt
                else if (t.MoiNhat!.Giay <= giay - _options.Nguong(khoa.Loai).SoGiay)
                {
                    _ds.Remove(khoa);
                }
            }
            return ketQua;
        }
    }

    // Lưu thất bại thì đánh dấu lại để lần sau thử tiếp
    public void DanhDauChuaLuu(IEnumerable<CanhBaoIp> canhBaos)
    {
        lock (_khoa)
        {
            foreach (var c in canhBaos)
            {
                if (_ds.TryGetValue((c.IpAddress, c.Loai), out var t) && t.Dot?.BatDau == c.BatDau)
                {
                    t.ChuaLuu = true;
                }
            }
        }
    }
}
