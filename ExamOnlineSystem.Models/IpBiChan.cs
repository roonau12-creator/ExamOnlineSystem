using System.ComponentModel.DataAnnotations;

namespace ExamOnlineSystem.Models;

// Một địa chỉ IP bị chặn truy cập website. Gỡ chặn là xóa dòng.
public class IpBiChan
{
    [Key]
    public int Id { get; set; }
    [MaxLength(64)]
    public string IpAddress { get; set; } = string.Empty;
    [MaxLength(500)]
    public string LyDo { get; set; } = string.Empty;
    public DateTime ChanLuc { get; set; }      // UTC
    public DateTime? HetHanLuc { get; set; }   // UTC; null là chặn đến khi gỡ
    [MaxLength(256)]
    public string NguoiChan { get; set; } = string.Empty;
}
