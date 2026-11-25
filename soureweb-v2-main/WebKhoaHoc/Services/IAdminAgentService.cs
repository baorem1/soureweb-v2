namespace WebKhoaHoc.Services
{
    public interface IAdminAgentService
    {
        Task<string> AskAsync(string question, string reportContext, CancellationToken cancellationToken = default);
    }
}
