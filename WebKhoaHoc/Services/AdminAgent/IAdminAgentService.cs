using WebKhoaHoc.Areas.Admin.Models;

namespace WebKhoaHoc.Services
{
    public interface IAdminAgentService
    {
        Task<string> AskAsync(
            string question,
            string reportContext,
            IReadOnlyList<AdminAgentChatMessage> history,
            CancellationToken cancellationToken = default);
    }
}
