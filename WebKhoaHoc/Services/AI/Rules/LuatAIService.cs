using System.Data;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public class LuatAIService : ILuatAIService
    {
        private readonly AppDbContext _context;

        public LuatAIService(AppDbContext context)
        {
            _context = context;
        }

        public Task<List<LuatAI>> GetAllAsync(CancellationToken cancellationToken = default) =>
            _context.LuatAIs
                .Include(rule => rule.NguoiCapNhat)
                .OrderBy(rule => rule.PhamVi)
                .ThenBy(rule => rule.ThuTuUuTien)
                .ThenBy(rule => rule.Id)
                .ToListAsync(cancellationToken);

        public Task<LuatAI?> GetAsync(int id, CancellationToken cancellationToken = default) =>
            _context.LuatAIs.FirstOrDefaultAsync(rule => rule.Id == id, cancellationToken);

        public async Task<LuatAI> CreateAsync(LuatAI rule, string? userId, CancellationToken cancellationToken = default)
        {
            if (!LuatAIPhamVi.IsValid(rule.PhamVi))
                throw new ArgumentException("Phạm vi luật AI không hợp lệ.", nameof(rule));

            rule.TenLuat = rule.TenLuat.Trim();
            rule.NoiDung = rule.NoiDung.Trim();
            rule.PhamVi = rule.PhamVi.Trim();
            rule.NguoiCapNhatId = userId;
            rule.NgayTao = DateTime.Now;
            rule.NgayCapNhat = DateTime.Now;
            _context.LuatAIs.Add(rule);
            await _context.SaveChangesAsync(cancellationToken);
            await AddHistoryAsync(rule, "Tạo luật", userId, cancellationToken);
            return rule;
        }

        public async Task<bool> UpdateAsync(LuatAI rule, string? userId, CancellationToken cancellationToken = default)
        {
            if (!LuatAIPhamVi.IsValid(rule.PhamVi))
                throw new ArgumentException("Phạm vi luật AI không hợp lệ.", nameof(rule));

            var current = await _context.LuatAIs.FirstOrDefaultAsync(item => item.Id == rule.Id, cancellationToken);
            if (current == null) return false;

            current.TenLuat = rule.TenLuat.Trim();
            current.NoiDung = rule.NoiDung.Trim();
            current.PhamVi = rule.PhamVi.Trim();
            current.KichHoat = rule.KichHoat;
            current.ThuTuUuTien = rule.ThuTuUuTien;
            current.NguoiCapNhatId = userId;
            current.NgayCapNhat = DateTime.Now;
            await _context.SaveChangesAsync(cancellationToken);
            await AddHistoryAsync(current, "Cập nhật luật", userId, cancellationToken);
            return true;
        }

        public async Task<bool> ToggleAsync(int id, string? userId, CancellationToken cancellationToken = default)
        {
            var rule = await GetAsync(id, cancellationToken);
            if (rule == null) return false;

            rule.KichHoat = !rule.KichHoat;
            rule.NguoiCapNhatId = userId;
            rule.NgayCapNhat = DateTime.Now;
            await _context.SaveChangesAsync(cancellationToken);
            await AddHistoryAsync(rule, rule.KichHoat ? "Bật luật" : "Tắt luật", userId, cancellationToken);
            return true;
        }

        public async Task<bool> MoveAsync(int id, int direction, string? userId, CancellationToken cancellationToken = default)
        {
            if (direction is not (-1 or 1)) return false;

            await using var transaction = await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
            var rule = await _context.LuatAIs
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (rule == null) return false;

            var rules = await _context.LuatAIs
                .OrderBy(item => item.ThuTuUuTien)
                .ThenBy(item => item.Id)
                .ToListAsync(cancellationToken);
            var index = rules.FindIndex(item => item.Id == id);
            var targetIndex = index + direction;
            if (index < 0 || targetIndex < 0 || targetIndex >= rules.Count) return false;

            var movedRule = rules[index];
            rules.RemoveAt(index);
            rules.Insert(targetIndex, movedRule);

            var now = DateTime.Now;
            for (var i = 0; i < rules.Count; i++)
            {
                if (rules[i].ThuTuUuTien != i)
                {
                    rules[i].ThuTuUuTien = i;
                    rules[i].NguoiCapNhatId = userId;
                    rules[i].NgayCapNhat = now;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await AddHistoryAsync(movedRule, "Đổi thứ tự ưu tiên", userId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        public Task<List<LuatAILichSu>> GetHistoryAsync(int id, CancellationToken cancellationToken = default) =>
            _context.LuatAILichSus
                .Include(history => history.NguoiThucHien)
                .Where(history => history.LuatAIId == id)
                .OrderByDescending(history => history.ThoiGian)
                .ToListAsync(cancellationToken);

        public async Task<bool> RestoreAsync(int ruleId, int historyId, string? userId, CancellationToken cancellationToken = default)
        {
            var history = await _context.LuatAILichSus.FirstOrDefaultAsync(
                item => item.Id == historyId && item.LuatAIId == ruleId,
                cancellationToken);
            var rule = history == null
                ? null
                : await _context.LuatAIs.FirstOrDefaultAsync(item => item.Id == ruleId, cancellationToken);
            if (history == null || rule == null) return false;

            rule.TenLuat = history.TenLuat;
            rule.NoiDung = history.NoiDung;
            rule.PhamVi = history.PhamVi;
            rule.KichHoat = history.KichHoat;
            rule.ThuTuUuTien = history.ThuTuUuTien;
            rule.NguoiCapNhatId = userId;
            rule.NgayCapNhat = DateTime.Now;
            await _context.SaveChangesAsync(cancellationToken);
            await AddHistoryAsync(rule, "Khôi phục phiên bản", userId, cancellationToken);
            return true;
        }

        public async Task<string> BuildPromptRulesAsync(
            string scope,
            CancellationToken cancellationToken = default)
        {
            if (!LuatAIPhamVi.IsBotScope(scope))
                throw new ArgumentException("Chọn Chatbox, Chatpage hoặc YouTube để xem luật áp dụng.", nameof(scope));

            var legacySharedScopes = new[] { "Mọi hội thoại", "CSKH", "CSKH web" };
            var includesLegacySharedRules = scope is LuatAIPhamVi.Chatbox or LuatAIPhamVi.Chatpage;
            var rules = await _context.LuatAIs
                .AsNoTracking()
                .Where(rule => rule.KichHoat &&
                    (rule.PhamVi == scope ||
                     rule.PhamVi == LuatAIPhamVi.AllBots ||
                     (includesLegacySharedRules && legacySharedScopes.Contains(rule.PhamVi))))
                .OrderBy(rule => rule.ThuTuUuTien)
                .ThenBy(rule => rule.Id)
                .ToListAsync(cancellationToken);
            var output = string.Join("\n", rules.Select(rule =>
                $"- Ưu tiên {rule.ThuTuUuTien}: {rule.TenLuat}: {rule.NoiDung}"));
            if (output.Length == 0)
                return $"Chưa có luật đang bật cho {LuatAIPhamVi.GetDisplayName(scope)}.";
            return output.Length <= 12000 ? output : output[..12000];
        }

        private async Task AddHistoryAsync(LuatAI rule, string action, string? userId, CancellationToken cancellationToken)
        {
            _context.LuatAILichSus.Add(new LuatAILichSu
            {
                LuatAIId = rule.Id,
                TenLuat = rule.TenLuat,
                NoiDung = rule.NoiDung,
                PhamVi = rule.PhamVi,
                KichHoat = rule.KichHoat,
                ThuTuUuTien = rule.ThuTuUuTien,
                HanhDong = action,
                NguoiThucHienId = userId,
                ThoiGian = DateTime.Now
            });
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
