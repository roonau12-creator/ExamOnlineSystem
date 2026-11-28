namespace ExamOnlineSystem.Middlewares;

// Request tự động lặp lại (tín hiệu từ trang làm bài, làm mới trang giám sát): thành công thì không tính vào
// cảnh báo "quá nhiều request", vì cả phòng máy dùng chung một IP sẽ vượt ngưỡng dù không có gì bất thường
[AttributeUsage(AttributeTargets.Method)]
public sealed class KhongDemRequestAttribute : Attribute
{
}
