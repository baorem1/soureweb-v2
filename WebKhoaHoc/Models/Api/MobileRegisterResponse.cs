namespace WebKhoaHoc.Models.Api;

/// <summary>Kết quả tạo tài khoản học viên từ ứng dụng mobile.</summary>
/// <param name="Message">Thông báo hướng dẫn học viên đăng nhập.</param>
/// <param name="EmailConfirmationRequired">Cho biết email có cần xác nhận trước khi đăng nhập hay không.</param>
public sealed record MobileRegisterResponse(
    string Message,
    bool EmailConfirmationRequired);
