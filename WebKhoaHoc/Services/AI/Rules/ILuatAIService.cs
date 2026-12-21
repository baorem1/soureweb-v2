using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public interface ILuatAIService
    {
        Task<List<LuatAI>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<LuatAI?> GetAsync(int id, CancellationToken cancellationToken = default);
        Task<LuatAI> CreateAsync(LuatAI rule, string? userId, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(LuatAI rule, string? userId, CancellationToken cancellationToken = default);
        Task<bool> ToggleAsync(int id, string? userId, CancellationToken cancellationToken = default);
        Task<bool> MoveAsync(int id, int direction, string? userId, CancellationToken cancellationToken = default);
        Task<List<LuatAILichSu>> GetHistoryAsync(int id, CancellationToken cancellationToken = default);
        Task<bool> RestoreAsync(int ruleId, int historyId, string? userId, CancellationToken cancellationToken = default);
        Task<string> BuildPromptRulesAsync(string scope, CancellationToken cancellationToken = default);
    }
}
