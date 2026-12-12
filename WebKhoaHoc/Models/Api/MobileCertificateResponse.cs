namespace WebKhoaHoc.Models.Api;

/// <summary>Chứng nhận hoàn thành khóa học dành cho ứng dụng mobile.</summary>
public sealed record MobileCertificateResponse(
    int Id,
    int CourseId,
    string CourseTitle,
    string StudentName,
    string Code,
    DateTimeOffset CompletedAt,
    DateTimeOffset IssuedAt,
    string Status,
    string? RevocationReason);
