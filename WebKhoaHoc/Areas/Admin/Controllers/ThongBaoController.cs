using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.ViewModels;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class ThongBaoController : Controller
{
    private const int MaxAttachmentCount = 5;
    private const long MaxTotalAttachmentSize = 25 * 1024 * 1024;
    private const long MaxRequestSize = MaxTotalAttachmentSize + 1024 * 1024;
    private readonly AppDbContext _context;
    private readonly ThongBaoService _notificationService;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ThongBaoController> _logger;

    public ThongBaoController(
        AppDbContext context,
        ThongBaoService notificationService,
        IWebHostEnvironment environment,
        ILogger<ThongBaoController> logger)
    {
        _context = context;
        _notificationService = notificationService;
        _environment = environment;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewBag.UserCount = await _context.Users.CountAsync(cancellationToken);
        return View(new ThongBaoBroadcastViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    public async Task<IActionResult> Send(
        ThongBaoBroadcastViewModel model,
        CancellationToken cancellationToken)
    {
        model.TieuDe = model.TieuDe?.Trim() ?? string.Empty;
        model.NoiDung = model.NoiDung?.Trim() ?? string.Empty;
        var files = model.TepDinhKems
            .Where(file => file.Length > 0)
            .ToList();

        if (files.Count > MaxAttachmentCount)
            ModelState.AddModelError(nameof(model.TepDinhKems), "Chỉ được đính kèm tối đa 5 tệp.");
        if (files.Sum(file => file.Length) > MaxTotalAttachmentSize)
            ModelState.AddModelError(nameof(model.TepDinhKems), "Tổng dung lượng tệp đính kèm không được vượt quá 25 MB.");

        var validatedFiles = new List<(IFormFile File, ValidatedUpload Upload)>();
        if (ModelState.IsValid)
        {
            foreach (var file in files)
            {
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                var validation = extension is ".jpg" or ".jpeg" or ".png" or ".webp"
                    ? await UploadFileValidator.ValidateImageAsync(file)
                    : await UploadFileValidator.ValidateDocumentAsync(file);

                if (!validation.IsValid)
                {
                    ModelState.AddModelError(nameof(model.TepDinhKems), validation.Error ?? "Tệp đính kèm không hợp lệ.");
                    break;
                }

                validatedFiles.Add((file, validation));
            }
        }

        if (!ModelState.IsValid)
        {
            ViewBag.UserCount = await _context.Users.CountAsync(cancellationToken);
            return View("Index", model);
        }

        var storageDirectory = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "notification-attachments");
        var savedPaths = new List<string>();
        try
        {
            Directory.CreateDirectory(storageDirectory);
            var attachments = new List<ThongBaoTepDinhKem>();
            foreach (var (file, upload) in validatedFiles)
            {
                var storedName = Guid.NewGuid().ToString("N") + upload.Extension;
                var fullPath = Path.Combine(storageDirectory, storedName);
                savedPaths.Add(fullPath);
                await System.IO.File.WriteAllBytesAsync(fullPath, upload.Bytes!, cancellationToken);

                var originalName = Path.GetFileName(file.FileName);
                if (string.IsNullOrWhiteSpace(originalName))
                    originalName = "attachment";
                if (originalName.Length > 255)
                    originalName = originalName[..255];

                attachments.Add(new ThongBaoTepDinhKem
                {
                    TenGoc = originalName,
                    TenLuu = storedName,
                    ContentType = upload.ContentType!,
                    KichThuoc = file.Length
                });
            }

            var recipientCount = await _notificationService.BroadcastToAllUsersAsync(
                model.TieuDe,
                model.NoiDung,
                attachments,
                cancellationToken);
            if (recipientCount == 0)
            {
                DeleteSavedFiles(savedPaths);
                return this.ErrorOrRedirect(
                    "Chưa có tài khoản người dùng để nhận thông báo.",
                    nameof(Index),
                    statusCode: StatusCodes.Status409Conflict);
            }

            TempData["Success"] = $"Đã gửi thông báo đến {recipientCount} tài khoản.";
            return this.RedirectOrJson(nameof(Index));
        }
        catch (Exception exception) when (
            exception is IOException ||
            exception is UnauthorizedAccessException ||
            exception is DbUpdateException)
        {
            DeleteSavedFiles(savedPaths);
            _logger.LogError(exception, "Failed to broadcast an admin notification.");
            return this.ErrorOrRedirect(
                "Không gửi được thông báo. Tệp đã tải lên được dọn nếu có thể; vui lòng thử lại.",
                nameof(Index),
                statusCode: StatusCodes.Status500InternalServerError);
        }
        catch
        {
            DeleteSavedFiles(savedPaths);
            throw;
        }
    }

    private void DeleteSavedFiles(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            try
            {
                if (System.IO.File.Exists(path))
                    System.IO.File.Delete(path);
            }
            catch (IOException exception)
            {
                _logger.LogError(exception, "Failed to remove a partially saved notification attachment.");
            }
            catch (UnauthorizedAccessException exception)
            {
                _logger.LogError(exception, "Failed to remove a partially saved notification attachment.");
            }
        }

    }
}
