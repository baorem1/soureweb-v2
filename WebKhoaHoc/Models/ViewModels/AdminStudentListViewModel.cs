namespace WebKhoaHoc.Models.ViewModels
{
    public sealed class AdminStudentListViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string StudentName { get; set; } = "Học viên";
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? AvatarUrl { get; set; }
        public bool IsVerified { get; set; }
        public bool IsLocked { get; set; }
        public DateTime FirstEnrolledAt { get; set; }
        public DateTime LatestEnrolledAt { get; set; }
        public int OwnedCourseCount { get; set; }
        public int CompletedCourseCount { get; set; }
        public int CompletedLessonCount { get; set; }
        public int TotalLessonCount { get; set; }
        public int OverallProgressPercent { get; set; }
        public List<AdminStudentCourseViewModel> Courses { get; set; } = new();
    }

    public sealed class AdminStudentCourseViewModel
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public DateTime EnrolledAt { get; set; }
        public int CompletedLessons { get; set; }
        public int TotalLessons { get; set; }
        public int ProgressPercent { get; set; }
    }
}
