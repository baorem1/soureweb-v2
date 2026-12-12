namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin khóa học và tiến độ dành cho người đã sở hữu khóa học.</summary>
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

/// <summary>Thông tin file video của một bài học đã sở hữu.</summary>
public sealed record MobileLessonVideoResponse(
    bool IsOwned,
    string? FilePath,
    string? ContentType,
    string? ExternalUrl);
