using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public interface IMobileProfileService
{
    Task<MobileProfileResponse?> GetProfileAsync(
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken);

    Task<MobileProfileResponse?> UpdateProfileAsync(
        string userId,
        bool isAdmin,
        UpdateMobileProfileRequest request,
        IFormFile? avatar,
        CancellationToken cancellationToken);
}
