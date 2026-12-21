using WebKhoaHoc.Models;
using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public interface IMobileAccessTokenService
{
    MobileLoginResponse? CreateToken(ApplicationUser user, IEnumerable<string> roles);
}
