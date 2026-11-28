using Microsoft.AspNetCore.Identity;

namespace ExamOnlineSystem.Services;

// Thông báo lỗi mật khẩu của Identity bằng tiếng Việt
public static class LoiMatKhau
{
    public static string Dich(IdentityError error) => error.Code switch
    {
        "PasswordMismatch" => "Mật khẩu hiện tại không đúng",
        "PasswordTooShort" => "Mật khẩu mới quá ngắn (ít nhất 6 ký tự)",
        "PasswordRequiresDigit" => "Mật khẩu mới phải có ít nhất một chữ số (0-9)",
        "PasswordRequiresLower" => "Mật khẩu mới phải có ít nhất một chữ thường",
        "PasswordRequiresUpper" => "Mật khẩu mới phải có ít nhất một chữ hoa",
        "PasswordRequiresNonAlphanumeric" => "Mật khẩu mới phải có ít nhất một ký tự đặc biệt",
        "PasswordRequiresUniqueChars" => "Mật khẩu mới cần nhiều ký tự khác nhau hơn",
        _ => error.Description
    };
}
