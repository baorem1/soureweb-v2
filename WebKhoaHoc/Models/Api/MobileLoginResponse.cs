namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin phiên đăng nhập mobile có thời hạn.</summary>
/// <param name="AccessToken">Bearer token dùng gọi các API được bảo vệ.</param>
/// <param name="TokenType">Loại token xác thực.</param>
/// <param name="ExpiresAt">Thời điểm hết hạn theo UTC.</param>
/// <param name="FullName">Tên hiển thị của học viên.</param>
public sealed record MobileLoginResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    string FullName);
