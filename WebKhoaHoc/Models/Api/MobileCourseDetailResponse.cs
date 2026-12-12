namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin chi tiết công khai của một khóa học.</summary>
/// <param name="Course">Thông tin chính của khóa học.</param>
/// <param name="Description">Mô tả chi tiết.</param>
/// <param name="Chapters">Danh sách chương và số bài học.</param>
public sealed record MobileCourseDetailResponse(
    MobileCourseResponse Course,
    string Description,
    IReadOnlyList<MobileCourseChapterResponse> Chapters);

/// <summary>Thông tin một chương trong khóa học.</summary>
/// <param name="Title">Tên chương.</param>
/// <param name="LessonTitles">Tiêu đề các bài học trong chương.</param>
public sealed record MobileCourseChapterResponse(
    string Title,
    IReadOnlyList<string> LessonTitles);
