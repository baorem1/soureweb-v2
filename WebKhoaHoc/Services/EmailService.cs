using System.Net;
using System.Net.Mail;

namespace WebKhoaHoc.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string body,
            CancellationToken cancellationToken = default)
        {
            var emailSettings = _config.GetSection("EmailSettings");
            var mail = emailSettings["Mail"];
            var password = emailSettings["Password"];
            var host = emailSettings["Host"];
            if (!int.TryParse(emailSettings["Port"], out var port) ||
                string.IsNullOrWhiteSpace(mail) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(host))
            {
                throw new InvalidOperationException("Thiếu cấu hình SMTP. Hãy cấu hình EmailSettings trong User Secrets hoặc biến môi trường.");
            }
            var displayName = emailSettings["DisplayName"];

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(mail, password)
            };

            using var mailMessage = new MailMessage
            {
                From = new MailAddress(mail, displayName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            mailMessage.To.Add(toEmail);

            // Dùng SendMailAsync thay vì Send
            await client.SendMailAsync(mailMessage, cancellationToken);
        }
    }
}