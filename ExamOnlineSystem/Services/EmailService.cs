using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace ExamOnlineSystem.Services;

// Cấu hình mục "Email" trong appsettings.json
public class EmailOptions
{
    public string Host { get; set; } = "";      // để trống = chưa cấu hình gửi email
    public int Port { get; set; } = 587;        // STARTTLS (SmtpClient không hỗ trợ cổng 465)
    public bool EnableSsl { get; set; } = true;
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public string FromAddress { get; set; } = ""; // để trống thì dùng UserName
    public string FromName { get; set; } = "Hệ thống thi trực tuyến";
    // Địa chỉ công khai của website, dùng để tạo liên kết trong email. Bắt buộc khi chạy thật
    public string DiaChiTrangWeb { get; set; } = "";
}

public record ThuCanGui(string NguoiNhan, string TieuDe, string NoiDungHtml);

// Hàng đợi gửi email: request trả về ngay, không chờ máy chủ SMTP
// (nếu chờ, thời gian phản hồi sẽ để lộ email nào có tài khoản)
public class HangDoiEmail
{
    private readonly Channel<ThuCanGui> _kenh = Channel.CreateBounded<ThuCanGui>(
        new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropWrite });

    public ChannelReader<ThuCanGui> Doc => _kenh.Reader;

    public void Them(ThuCanGui thu) => _kenh.Writer.TryWrite(thu);
}

public class GuiEmailService : BackgroundService
{
    private readonly HangDoiEmail _hangDoi;
    private readonly IOptionsMonitor<EmailOptions> _options;
    private readonly IHostEnvironment _moiTruong;
    private readonly ILogger<GuiEmailService> _logger;

    public GuiEmailService(HangDoiEmail hangDoi, IOptionsMonitor<EmailOptions> options,
        IHostEnvironment moiTruong, ILogger<GuiEmailService> logger)
    {
        _hangDoi = hangDoi;
        _options = options;
        _moiTruong = moiTruong;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var thu in _hangDoi.Doc.ReadAllAsync(stoppingToken))
        {
            try
            {
                await GuiAsync(thu, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Không gửi được email \"{TieuDe}\" tới {NguoiNhan}", thu.TieuDe, thu.NguoiNhan);
            }
        }
    }

    private async Task GuiAsync(ThuCanGui thu, CancellationToken stoppingToken)
    {
        var o = _options.CurrentValue;
        if (string.IsNullOrWhiteSpace(o.Host))
        {
            // Máy lập trình chưa cấu hình SMTP: in nội dung ra console để thử chức năng.
            // Khi chạy thật thì không ghi nội dung vì trong đó có liên kết bí mật
            if (_moiTruong.IsDevelopment())
            {
                _logger.LogWarning("Chưa cấu hình Email:Host. Email tới {NguoiNhan} - {TieuDe}:\n{NoiDung}",
                    thu.NguoiNhan, thu.TieuDe, thu.NoiDungHtml);
            }
            else
            {
                _logger.LogError("Chưa cấu hình Email:Host nên không gửi được email tới {NguoiNhan}", thu.NguoiNhan);
            }
            return;
        }

        var nguoiGui = string.IsNullOrWhiteSpace(o.FromAddress) ? o.UserName : o.FromAddress;
        using var message = new MailMessage
        {
            From = new MailAddress(nguoiGui, o.FromName, Encoding.UTF8),
            Subject = thu.TieuDe,
            SubjectEncoding = Encoding.UTF8,
            Body = thu.NoiDungHtml,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = true
        };
        message.To.Add(thu.NguoiNhan);

        using var smtp = new SmtpClient(o.Host, o.Port) { EnableSsl = o.EnableSsl };
        if (!string.IsNullOrWhiteSpace(o.UserName))
        {
            smtp.Credentials = new NetworkCredential(o.UserName, o.Password);
        }

        // SendMailAsync không tự hết giờ, tránh một thư bị treo làm kẹt cả hàng đợi
        using var hetGio = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        hetGio.CancelAfter(TimeSpan.FromSeconds(30));
        await smtp.SendMailAsync(message, hetGio.Token);
    }
}
