namespace WebKhoaHoc.Models.Api;

/// <summary>Thông báo kết quả yêu cầu khôi phục mật khẩu.</summary>
/// <param name="Message">Thông báo dành cho người dùng.</param>
public sealed record PasswordResetResponse(string Message);
