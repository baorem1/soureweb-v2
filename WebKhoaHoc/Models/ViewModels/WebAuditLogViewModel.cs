using WebKhoaHoc.Models;

namespace WebKhoaHoc.Models.ViewModels;

public sealed class WebAuditLogViewModel
{
    public IReadOnlyList<WebAuditLog> Logs { get; init; } = [];
    public DateTime FromUtc { get; init; }
    public DateTime ToUtc { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int TotalCount { get; init; }
}
