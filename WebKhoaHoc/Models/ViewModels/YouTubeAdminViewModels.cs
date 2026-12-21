using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models.ViewModels
{
    public class YouTubeAdminViewModel
    {
        public bool IsConfigured { get; set; }
        public bool GeminiConfigured { get; set; }
        public bool IsConnected { get; set; }
        public string? ChannelId { get; set; }
        public string? ChannelTitle { get; set; }
        public bool AutoReplyEnabled { get; set; }
        public int AutoRepliesToday { get; set; }
        public List<YouTubeVideoViewModel> Videos { get; set; } = [];
        public string? NextVideosPageToken { get; set; }
        public List<YouTubeCommentViewModel> Comments { get; set; } = [];
        public string? NextCommentsPageToken { get; set; }
    }

    public class YouTubeVideoViewModel
    {
        public string VideoId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? ThumbnailUrl { get; set; }
        public DateTime? PublishedAt { get; set; }
        public string PrivacyStatus { get; set; } = string.Empty;
    }

    public class YouTubeCommentViewModel
    {
        public string CommentId { get; set; } = string.Empty;
        public string VideoId { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public DateTime? PublishedAt { get; set; }
        public int ReplyCount { get; set; }
        public YouTubeAutoReplyStatus? AutoReplyStatus { get; set; }
        public string? GeneratedReply { get; set; }
        public string? AutoReplyError { get; set; }
    }

    public class YouTubeVideoUploadViewModel
    {
        [Required, StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [StringLength(5000)]
        public string Description { get; set; } = string.Empty;

        [Required, RegularExpression("^(private|unlisted|public)$")]
        public string PrivacyStatus { get; set; } = "private";
    }

}
