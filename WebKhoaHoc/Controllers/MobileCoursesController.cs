using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.IdentityModel.Tokens.Jwt;
using WebKhoaHoc.Models.Api;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Controllers;

/// <summary>API danh mục khóa học công khai dành cho ứng dụng mobile.</summary>
[ApiController]
[Route("api/mobile/courses")]
public sealed class MobileCoursesController : ControllerBase
{
    private static readonly HashSet<string> SupportedPriceFilters =
    [
        "free",
        "combo",
        "99k",
        "149k",
        "199k",
        "over199k"
    ];

    private readonly IMobileCourseCatalogService _courseCatalogService;

    public MobileCoursesController(IMobileCourseCatalogService courseCatalogService)
    {
        _courseCatalogService = courseCatalogService;
    }

    /// <summary>Tìm kiếm và lọc danh sách khóa học đang được mở.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(MobileCourseCatalogResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MobileCourseCatalogResponse>> GetCourses(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] int? level,
        [FromQuery] string? priceFilter,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (search?.Length > 120 ||
            categoryId is <= 0 ||
            level is < 0 or > 2 ||
            page < 1 ||
            page > 100_000 ||
            pageSize is < 1 or > 50)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bộ lọc khóa học không hợp lệ",
                Detail = "Kiểm tra từ khóa, danh mục, cấp độ và phân trang."
            });
        }

        var normalizedPriceFilter = priceFilter?.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(normalizedPriceFilter) &&
            !SupportedPriceFilters.Contains(normalizedPriceFilter))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Mức giá không hợp lệ",
                Detail = "Hãy chọn mức giá được hỗ trợ."
            });
        }

        var result = await _courseCatalogService.GetCatalogAsync(
            search,
            categoryId,
            level,
            normalizedPriceFilter,
            page,
            pageSize,
            cancellationToken);
        return Ok(result);
    }

    /// <summary>Lấy thông tin công khai và nội dung đề cương của khóa học.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MobileCourseDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MobileCourseDetailResponse>> GetCourse(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Mã khóa học không hợp lệ"
            });

        var course = await _courseCatalogService.GetCourseAsync(id, cancellationToken);
        return course == null ? NotFound() : Ok(course);
    }

    /// <summary>Lấy danh sách khóa học đã được sở hữu và cấp quyền học.</summary>
    [HttpGet("owned")]
    [Authorize(AuthenticationSchemes = MobileAuthDefaults.BearerScheme)]
    [ProducesResponseType(typeof(IReadOnlyList<MobileOwnedCourseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MobileOwnedCourseResponse>>> GetOwnedCourses(
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var courses = await _courseCatalogService.GetOwnedCoursesAsync(
            userId,
            cancellationToken);
        return Ok(courses);
    }

    /// <summary>Lấy nội dung học tập và tiến độ của khóa học đã sở hữu.</summary>
    [HttpGet("{id:int}/learning")]
    [Authorize(AuthenticationSchemes = MobileAuthDefaults.BearerScheme)]
    [ProducesResponseType(typeof(MobileLearningResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MobileLearningResponse>> GetLearning(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var learning = await _courseCatalogService.GetLearningAsync(
            id,
            userId,
            cancellationToken);
        if (learning == null)
            return NotFound();
        return Ok(learning);
    }

    /// <summary>Phát video bài học của khóa học đã sở hữu.</summary>
    [HttpGet("{courseId:int}/lessons/{lessonId:int}/video")]
    [Authorize(AuthenticationSchemes = MobileAuthDefaults.BearerScheme)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLessonVideo(
        int courseId,
        int lessonId,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var video = await _courseCatalogService.GetLessonVideoAsync(
            courseId,
            lessonId,
            userId,
            User.IsInRole("Admin"),
            cancellationToken);
        if (video == null)
            return NotFound();
        if (!video.IsAccessible)
            return Forbid();
        if (!string.IsNullOrWhiteSpace(video.ExternalUrl))
            return Redirect(video.ExternalUrl);
        if (string.IsNullOrWhiteSpace(video.FilePath) ||
            !System.IO.File.Exists(video.FilePath))
            return NotFound();

        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.Pragma = "no-cache";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Disposition"] = "inline";
        Response.Headers["Accept-Ranges"] = "bytes";
        var stream = new FileStream(
            video.FilePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read);
        return new FileStreamResult(
            stream,
            video.ContentType ?? "video/mp4")
        {
            EnableRangeProcessing = true
        };
    }

    /// <summary>Đánh dấu một bài học đã hoàn thành theo thứ tự khóa học.</summary>
    [HttpPost("{courseId:int}/lessons/{lessonId:int}/complete")]
    [Authorize(AuthenticationSchemes = MobileAuthDefaults.BearerScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CompleteLesson(
        int courseId,
        int lessonId,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var completed = await _courseCatalogService.CompleteLessonAsync(
            courseId,
            lessonId,
            userId,
            cancellationToken);
        if (!completed)
            return StatusCode(StatusCodes.Status403Forbidden);
        return NoContent();
    }

    /// <summary>Lấy danh sách chứng nhận hoàn thành khóa học của tài khoản.</summary>
    [HttpGet("certificates")]
    [Authorize(AuthenticationSchemes = MobileAuthDefaults.BearerScheme)]
    [ProducesResponseType(typeof(IReadOnlyList<MobileCertificateResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MobileCertificateResponse>>> GetCertificates(
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var certificates = await _courseCatalogService.GetCertificatesAsync(
            userId,
            cancellationToken);
        return Ok(certificates);
    }

    /// <summary>Lấy hoặc cấp chứng nhận khi khóa học đã hoàn thành 100%.</summary>
    [HttpGet("{courseId:int}/certificate")]
    [Authorize(AuthenticationSchemes = MobileAuthDefaults.BearerScheme)]
    [ProducesResponseType(typeof(MobileCertificateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MobileCertificateResponse>> GetCertificate(
        int courseId,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var certificate = await _courseCatalogService.GetCertificateAsync(
            userId,
            courseId,
            cancellationToken);
        return certificate == null ? NotFound() : Ok(certificate);
    }
}
