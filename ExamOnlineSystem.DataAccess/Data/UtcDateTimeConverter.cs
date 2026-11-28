using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ExamOnlineSystem.Data;

// Cột datetime2 của SQL Server không lưu múi giờ nên giá trị đọc lên có Kind = Unspecified.
// Quy ước của hệ thống: lưu giờ UTC (giờ địa phương được đổi sang UTC khi ghi), đọc lên gắn Kind = Utc
// để so sánh, ToLocalTime() và xuất JSON đúng.
public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter() : base(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
    {
    }
}
