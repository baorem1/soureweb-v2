using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models
{
    public enum FacebookPagePostType
    {
        CoursePublished = 0,
        StudentGraduated = 1,
        Manual = 2
    }

    public enum FacebookPagePostStatus
    {
        PendingReview = 0,
        Publishing = 1,
        Published = 2,
        PendingPublish = 3,
        Failed = 4
    }

    public class FacebookPagePost
    {
        public int Id { get; set; }

        [Required, StringLength(5000)]
        public string Message { get; set; } = string.Empty;

        [Required, StringLength(64)]
        public string EventKey { get; set; } = string.Empty;

        public FacebookPagePostType Type { get; set; }
        public FacebookPagePostStatus Status { get; set; } = FacebookPagePostStatus.PendingReview;
        public int? KhoaHocId { get; set; }
        public int PublishAttempts { get; set; }
        public DateTime NextAttemptAt { get; set; } = DateTime.Now;
        public DateTime? PublishingStartedAt { get; set; }

        [StringLength(200)]
        public string? FacebookPostId { get; set; }

        [StringLength(2000)]
        public string? LastError { get; set; }

        [StringLength(450)]
        public string? CreatedByUserId { get; set; }

        [StringLength(450)]
        public string? PublishedByUserId { get; set; }

        [StringLength(450)]
        public string? StudentUserId { get; set; }

        [StringLength(5000)]
        public string? AnonymousMessage { get; set; }

        [StringLength(2048)]
        public string? ImageUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? PublishedAt { get; set; }
    }
}
