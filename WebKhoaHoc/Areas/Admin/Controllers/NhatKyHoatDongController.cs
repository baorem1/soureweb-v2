using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models.ViewModels;

namespace WebKhoaHoc.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class NhatKyHoatDongController : Controller
{
    private const int PageSize = 50;
    private readonly AppDbContext _dbContext;

    public NhatKyHoatDongController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        DateTime? fromUtc,
        DateTime? toUtc,
        string? search,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var todayUtc = DateTime.UtcNow.Date;
        var startUtc = (fromUtc ?? todayUtc.AddDays(-7)).Date;
        var endUtc = (toUtc ?? todayUtc).Date;
        if (startUtc > todayUtc)
            startUtc = todayUtc;
        if (endUtc > todayUtc)
            endUtc = todayUtc;
        if (endUtc < startUtc)
            endUtc = startUtc;

        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        page = Math.Max(1, page);

        var query = _dbContext.WebAuditLogs
            .AsNoTracking()
            .Where(log => log.OccurredAtUtc >= startUtc &&
                          log.OccurredAtUtc < endUtc.AddDays(1));

        if (search is not null)
        {
            query = query.Where(log =>
                (log.ActorName != null && log.ActorName.Contains(search)) ||
                log.Path.Contains(search) ||
                log.EventType.Contains(search) ||
                (log.IpAddress != null && log.IpAddress.Contains(search)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Min(page, totalPages);

        var logs = await query
            .OrderByDescending(log => log.OccurredAtUtc)
            .ThenByDescending(log => log.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        return View(new WebAuditLogViewModel
        {
            Logs = logs,
            FromUtc = startUtc,
            ToUtc = endUtc,
            Search = search,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }
}
