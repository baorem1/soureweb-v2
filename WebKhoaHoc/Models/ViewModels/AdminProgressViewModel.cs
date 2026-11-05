namespace WebKhoaHoc.Models.ViewModels
{
    public class AdminProgressViewModel
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public int TotalLessons { get; set; }
        public int TotalStudents { get; set; }
        public int CompletedStudents { get; set; }
        public double AverageProgress { get; set; }
        public List<AdminStudentProgressViewModel> Students { get; set; } = new();
    }

    public class AdminStudentProgressViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string StudentName { get; set; } = "Học viên";
        public string Email { get; set; } = string.Empty;
        public int CompletedLessons { get; set; }
        public int TotalLessons { get; set; }
        public int ProgressPercent { get; set; }
        public string? LastLessonTitle { get; set; }
        public DateTime? LastCompletedAt { get; set; }
    }
}
