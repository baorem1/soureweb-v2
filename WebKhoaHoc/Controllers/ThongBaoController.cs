using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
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
    private readonly IWebHostEnvironment _environment;

    public ThongBaoController(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        ThongBaoService thongBaoService,
        IWebHostEnvironment environment)
    {
        _context = context;
        _userManager = userManager;
        _thongBaoService = thongBaoService;
        _environment = environment;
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
            .Include(notification => notification.TepDinhKems)
            .Where(notification =>
                notification.UserId == user.Id &&
                (notification.Loai != LoaiThongBao.KhoaHocMoi ||
                 notification.DoiTuongId == null ||
                 _context.KhoaHocs.Any(course => course.Id == notification.DoiTuongId)))
            .OrderByDescending(notification => notification.NgayTao)
            .Take(100)
            .ToListAsync(cancellationToken);

        ViewBag.UnreadCount = notifications.Count(notification => notification.NgayDoc == null);
        return View(notifications);
    }

    [HttpGet]
    public async Task<IActionResult> Attachment(int id, bool download = false, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var attachment = await _context.ThongBaoTepDinhKems
            .AsNoTracking()
            .Include(item => item.ThongBao)
            .FirstOrDefaultAsync(
                item => item.Id == id && item.ThongBao.UserId == user.Id,
                cancellationToken);
        if (attachment == null ||
            !string.Equals(Path.GetFileName(attachment.TenLuu), attachment.TenLuu, StringComparison.Ordinal))
        {
            return NotFound();
        }

        var directory = Path.GetFullPath(Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "notification-attachments"));
        var directoryPrefix = directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(directory, attachment.TenLuu));
        if (!path.StartsWith(directoryPrefix, StringComparison.OrdinalIgnoreCase) ||
            !System.IO.File.Exists(path))
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (!download && attachment.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            return PhysicalFile(path, attachment.ContentType);

        return PhysicalFile(path, attachment.ContentType, attachment.TenGoc);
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

        var isStaleCourseNotification =
            notification.Loai == LoaiThongBao.KhoaHocMoi &&
            notification.DoiTuongId.HasValue &&
            !await _context.KhoaHocs.AnyAsync(
                course => course.Id == notification.DoiTuongId.Value,
                cancellationToken);

        if (notification.NgayDoc == null)
        {
            notification.NgayDoc = DateTime.Now;
            await _context.SaveChangesAsync(cancellationToken);
        }

        if (isStaleCourseNotification)
            return RedirectToAction(nameof(Index));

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
