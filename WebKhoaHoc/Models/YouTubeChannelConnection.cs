using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models
{
    public class YouTubeChannelConnection
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string ChannelId { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string ChannelTitle { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string UploadsPlaylistId { get; set; } = string.Empty;

        [Required]
        public string EncryptedRefreshToken { get; set; } = string.Empty;

        public bool AutoReplyEnabled { get; set; }
        public DateTime? AutoReplyStartedAtUtc { get; set; }
        public DateTime ConnectedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public enum YouTubeAutoReplyStatus
    {
        Processing,
        Posting,
        Replied,
        Skipped,
        Failed
    }

    public class YouTubeAutoReplyLog
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string CommentId { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string VideoId { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? GeneratedReply { get; set; }

        [StringLength(1500)]
        public string? LastError { get; set; }

        public YouTubeAutoReplyStatus Status { get; set; }
        public DateTime CommentPublishedAtUtc { get; set; }
        public DateTime? AttemptedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
