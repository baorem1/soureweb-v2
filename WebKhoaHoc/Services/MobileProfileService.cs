using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models.Api;
using WebKhoaHoc.Helpers;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services;

public sealed class MobileProfileService : IMobileProfileService
{
    private readonly AppDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _hostEnvironment;

    public MobileProfileService(
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment hostEnvironment)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _hostEnvironment = hostEnvironment;
    }

    public async Task<MobileProfileResponse?> GetProfileAsync(
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var profile = await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new
            {
                user.HoTen,
                user.Email,
                user.PhoneNumber,
                user.AnhDaiDien,
                user.NgaySinh,
                CompletedLessons = user.TienDoHocs.Count(progress =>
                    progress.DaHoanThanh),
                OwnedCourses = user.DangKyKhoaHocs.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (profile is null)
            return null;

        var level = (profile.CompletedLessons / 5) + 1;
        var levelName = level switch
        {
            >= 20 => "Huyền Thoại",
            >= 15 => "Cao Thủ",
            >= 10 => "Chuyên Gia",
            >= 5 => "Học Viên Tích Cực",
            _ => "Tân Binh"
        };

        return new MobileProfileResponse(
            profile.HoTen ?? string.Empty,
            profile.Email ?? string.Empty,
            profile.PhoneNumber,
            profile.AnhDaiDien,
            profile.NgaySinh.HasValue
                ? DateOnly.FromDateTime(profile.NgaySinh.Value)
                : null,
            isAdmin ? "Quản Trị Viên" : "Học Viên",
            profile.CompletedLessons,
            profile.OwnedCourses,
            level,
            levelName,
            (profile.CompletedLessons % 5) * 20);
    }

    public async Task<MobileProfileResponse?> UpdateProfileAsync(
        string userId,
        bool isAdmin,
        UpdateMobileProfileRequest request,
        IFormFile? avatar,
        CancellationToken cancellationToken)
    {
        var fullName = request.FullName.Trim();
        if (fullName.Length is < 2 or > 100)
            throw new ArgumentException("Họ tên phải có từ 2 đến 100 ký tự.");

        var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
            ? null
            : request.PhoneNumber.Trim();
        if (phoneNumber != null &&
            (phoneNumber.Length > 20 ||
             !phoneNumber.All(character =>
                 char.IsDigit(character) ||
                 character is '+' or '-' or ' ' or '(' or ')')))
        {
            throw new ArgumentException("Số điện thoại không hợp lệ.");
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return null;

        if (avatar != null)
        {
            var avatarUpload = await UploadFileValidator.ValidateImageAsync(avatar);
            if (!avatarUpload.IsValid)
                throw new ArgumentException(avatarUpload.Error);

            var uploadDirectory = Path.Combine(
                _hostEnvironment.WebRootPath,
                "uploads",
                "avatars");
            var fileName = await UploadFileValidator.SaveAsync(
                avatarUpload,
                uploadDirectory);
            var oldAvatar = user.AnhDaiDien;
            user.AnhDaiDien = "/uploads/avatars/" + fileName;

            if (!string.IsNullOrWhiteSpace(oldAvatar) &&
                oldAvatar.StartsWith("/uploads/avatars/", StringComparison.OrdinalIgnoreCase))
            {
                var oldFile = Path.Combine(
                    _hostEnvironment.WebRootPath,
                    "uploads",
                    "avatars",
                    Path.GetFileName(oldAvatar));
                if (File.Exists(oldFile))
                    File.Delete(oldFile);
            }
        }

        user.HoTen = fullName;
        user.PhoneNumber = phoneNumber;
        user.NgaySinh = request.BirthDate.HasValue
            ? request.BirthDate.Value.ToDateTime(TimeOnly.MinValue)
            : null;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new ArgumentException(
                result.Errors.FirstOrDefault()?.Description ??
                "Không thể cập nhật hồ sơ.");
        }

        return await GetProfileAsync(
            userId,
            isAdmin,
            cancellationToken);
    }
}
