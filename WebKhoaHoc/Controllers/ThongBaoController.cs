using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Controllers;

[Authorize]
public class ThongBaoController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ThongBaoService _thongBaoService;

    public ThongBaoController(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        ThongBaoService thongBaoService)
    {
        _context = context;
        _userManager = userManager;
        _thongBaoService = thongBaoService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        await _thongBaoService.CreateStudyRemindersAsync(user.Id, cancellationToken);

        var notifications = await _context.ThongBaos
            .AsNoTracking()
            .Where(notification => notification.UserId == user.Id)
            .OrderByDescending(notification => notification.NgayTao)
            .Take(100)
            .ToListAsync(cancellationToken);

        ViewBag.UnreadCount = notifications.Count(notification => notification.NgayDoc == null);
        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(int id, CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var notification = await _context.ThongBaos
            .FirstOrDefaultAsync(item => item.Id == id && item.UserId == user.Id, cancellationToken);
        if (notification == null)
            return NotFound();

        if (notification.NgayDoc == null)
        {
            notification.NgayDoc = DateTime.Now;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return Url.IsLocalUrl(notification.DuongDan)
            ? LocalRedirect(notification.DuongDan)
            : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        await _context.ThongBaos
            .Where(notification => notification.UserId == user.Id && notification.NgayDoc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(notification => notification.NgayDoc, DateTime.Now),
                cancellationToken);

        return RedirectToAction(nameof(Index));
    }
}
