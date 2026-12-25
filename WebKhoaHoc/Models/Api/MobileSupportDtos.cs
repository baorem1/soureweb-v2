using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models.Api;

/// <summary>Payload gửi một tin nhắn hỗ trợ từ ứng dụng mobile.</summary>
public sealed record SendMobileSupportMessageRequest
{
    [Required, StringLength(2000, MinimumLength = 1)]
    public required string Message { get; init; }
}

/// <summary>Payload tạo báo cáo lỗi từ ứng dụng mobile.</summary>
public sealed record CreateMobileBugReportRequest
{
    [Required, StringLength(200)]
    public required string Category { get; init; }

    [Required, StringLength(2000, MinimumLength = 10)]
    public required string Description { get; init; }

    [StringLength(500)]
    public string? PageUrl { get; init; }
}

/// <summary>Một tin nhắn trong cuộc trò chuyện hỗ trợ mobile.</summary>
public sealed record MobileSupportMessageResponse(
    int Id,
    string SenderRole,
    string Content,
    DateTimeOffset SentAt);

/// <summary>Cuộc trò chuyện hỗ trợ của tài khoản mobile hiện tại.</summary>
public sealed record MobileSupportConversationResponse(
    int Id,
    string Status,
    IReadOnlyList<MobileSupportMessageResponse> Messages);

/// <summary>Thông tin báo lỗi đã tiếp nhận từ ứng dụng mobile.</summary>
public sealed record MobileBugReportResponse(
    int Id,
    string Category,
    string Description,
    string Status,
    string StatusLabel,
    string? AdminReply,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
