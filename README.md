
## Tài khoản Admin mẫu

Trong môi trường Development, nếu chưa có tài khoản mẫu:

- Email: `admin@edutech.com`
- Mật khẩu: `Admin@123`

Chỉ dùng tài khoản này để phát triển local. Không dùng mật khẩu mặc định khi triển khai.
---------------------------------------------------------

cloudflared tunnel --url https://localhost:7058 --no-tls-verify
----(lấy mã xác minh fb)
$project = 'C:\Users\tieub\source\repos\WebKhoaHoc\WebKhoaHoc\WebKhoaHoc.csproj'
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 32
$rng.GetBytes($bytes)
$rng.Dispose()

$verifyToken = [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
dotnet user-secrets set "FacebookMessenger:VerifyToken" $verifyToken --project $project
Set-Clipboard -Value $verifyToken
Write-Host "Đã lưu mã và copy vào clipboard. Hãy dán vào ô 'Xác minh mã' trong Meta."

-----(secset 3 fb)
$project = 'C:\Users\tieub\source\repos\WebKhoaHoc\WebKhoaHoc\WebKhoaHoc.csproj'
$tokenInput = Read-Host 'Dán Page Access Token mới' -AsSecureString
$pageToken = [System.Net.NetworkCredential]::new('', $tokenInput).Password
dotnet user-secrets set "FacebookMessenger:PageAccessToken" $pageToken --project $project
Remove-Variable tokenInput, pageToken

## Gắn Facebook Messenger webhook

1. Khởi động website HTTPS trên `https://localhost:7058`.
2. Khởi động Cloudflare tunnel trỏ tới website và lấy URL HTTPS công khai.
3. Trong Meta for Developers, mở app → **Messenger → Settings**.
4. Trong phần **Webhooks**, nhập:
   - Callback URL: `<tunnel-url>/webhooks/facebook`
   - Verify token: giá trị `FacebookMessenger:VerifyToken` trong User Secrets
5. Bấm **Verify and Save**.
6. Đăng ký Page trong phần **Webhooks** hoặc **Connected Page**:
   - Chọn Page cần nhận tin
   - Subscribe field `messages`
   - Khuyến nghị thêm `messaging_postbacks`
7. Lưu đủ cấu hình trong User Secrets:
   - `FacebookMessenger:PageId`
   - `FacebookMessenger:PageAccessToken`
   - `FacebookMessenger:AppSecret`
   - `FacebookMessenger:GraphApiVersion`
   - `FacebookMessenger:VerifyToken`
   - `FacebookMessenger:PublicBaseUrl`

Ví dụ URL đang dùng tạm: `https://champion-trustees-enhancement-someone.trycloudflare.com/webhooks/facebook`.
URL tunnel tạm thời có thể thay đổi sau khi khởi động lại. Sau đó phải vào Meta cập nhật lại Callback URL.






