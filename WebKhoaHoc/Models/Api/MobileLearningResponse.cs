namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin nội dung học đầy đủ hoặc bài học thử của khóa học.</summary>
public sealed record MobileLearningResponse(
    int CourseId,
    string CourseTitle,
    bool IsOwned,
    int CompletedLessonCount,
    int TotalLessonCount,
    int ProgressPercent,
    int? LastLessonId,
    IReadOnlyList<MobileLearningChapterResponse> Chapters);

/// <summary>Chương và các bài học trong luồng học mobile.</summary>
public sealed record MobileLearningChapterResponse(
    int Id,
    string Title,
    IReadOnlyList<MobileLearningLessonResponse> Lessons);

/// <summary>Một bài học trong luồng học mobile.</summary>
public sealed record MobileLearningLessonResponse(
    int Id,
    string Title,
    string? Summary,
    string? VideoUrl,
    bool IsCompleted,
    bool IsLocked);

/// <summary>Khóa học đã được người dùng sở hữu.</summary>
public sealed record MobileOwnedCourseResponse(
    int Id,
    string Title,
    string? CoverImage,
    int ProgressPercent,
    int CompletedLessonCount,
    int TotalLessonCount);

/// <summary>Thông tin video của bài học mà tài khoản có quyền truy cập.</summary>
public sealed record MobileLessonVideoResponse(
    bool IsAccessible,
    string? FilePath,
    string? ContentType,
    string? ExternalUrl);
