namespace WebKhoaHoc.Services
{
    public interface IEmailService
    {
        // Hàm này phải trả về Task và có 3 tham số đúng như dưới
        Task SendEmailAsync(
            string toEmail,
            string subject,
            string body,
            CancellationToken cancellationToken = default);
    }
}