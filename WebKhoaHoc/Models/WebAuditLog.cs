using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models;

public sealed class WebAuditLog
{
    public long Id { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    [MaxLength(64)]
    public string EventType { get; set; } = string.Empty;
    [MaxLength(450)]
    public string? ActorUserId { get; set; }
    [MaxLength(256)]
    public string? ActorName { get; set; }
    [MaxLength(10)]
    public string HttpMethod { get; set; } = string.Empty;
    [MaxLength(512)]
    public string Path { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    [MaxLength(45)]
    public string? IpAddress { get; set; }
    [MaxLength(512)]
    public string? UserAgent { get; set; }
    [MaxLength(64)]
    public string TraceId { get; set; } = string.Empty;
}
