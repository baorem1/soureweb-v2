using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models.Api;

/// <summary>Yêu cầu tạo đơn khóa học thử nghiệm từ ứng dụng mobile.</summary>
public sealed record CreateMobileOrderRequest
{
    /// <summary>Mã khóa học muốn đặt.</summary>
    [Range(1, int.MaxValue)]
    public int CourseId { get; init; }
}
