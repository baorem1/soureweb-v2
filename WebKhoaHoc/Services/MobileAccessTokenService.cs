using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public static class MobileAuthDefaults
{
    public const string BearerScheme = "MobileBearer";
    public const string Issuer = "WebKhoaHoc";
    public const string Audience = "WebKhoaHoc.Mobile";
}

public sealed class MobileAccessTokenService : IMobileAccessTokenService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(8);
    private readonly IConfiguration _configuration;
    private readonly ILogger<MobileAccessTokenService> _logger;

    public MobileAccessTokenService(
        IConfiguration configuration,
        ILogger<MobileAccessTokenService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public MobileLoginResponse? CreateToken(ApplicationUser user, IEnumerable<string> roles)
    {
        var secret = _configuration["MobileAuth:JwtSecret"];
        if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
        {
            _logger.LogError("MobileAuth:JwtSecret is missing or shorter than 32 bytes.");
            return null;
        }

        var issuer = _configuration["MobileAuth:Issuer"] ?? MobileAuthDefaults.Issuer;
        var audience = _configuration["MobileAuth:Audience"] ?? MobileAuthDefaults.Audience;
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.Add(TokenLifetime);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Name, user.HoTen ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        claims.AddRange(roles.Select(role => new Claim("role", role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            now.UtcDateTime,
            expiresAt.UtcDateTime,
            credentials);

        return new MobileLoginResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            "Bearer",
            expiresAt,
            user.HoTen ?? string.Empty);
    }
}
