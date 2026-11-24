namespace WebKhoaHoc.Areas.Admin.Models
{
    public sealed class DashboardCourseEnrollmentViewModel
    {
        public int CourseId { get; init; }
        public string CourseName { get; init; } = string.Empty;
        public int EnrollmentCount { get; init; }
        public List<DashboardEnrolledStudentViewModel> Students { get; set; } = new();
    }

    public sealed class DashboardEnrolledStudentViewModel
    {
        public string FullName { get; init; } = string.Empty;
        public string? Email { get; init; }
        public DateTime EnrolledAt { get; init; }
    }
}
