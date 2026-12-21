using System.Security.Cryptography;
using System.Text;

namespace WebKhoaHoc.Services;

public sealed class PasswordResetOtpHasher
{
    private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);

    public byte[] Hash(string code) =>
        HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(code));
}
