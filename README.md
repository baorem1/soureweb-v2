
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

--payos
lay hót
https://localhost:7058/GioHang/PayOSWebhookSetup
--setup host
$project = 'C:\Users\tieub\source\repos\WebKhoaHoc\WebKhoaHoc\WebKhoaHoc.csproj'
dotnet user-secrets set "PayOS:BaseUrl" "https://fair-dark-shadows-guestbook.trycloudflare.com" --project $project

## Triển khai website lên hosting

- Cấu hình `ConnectionStrings__DefaultConnection` và các khóa dịch vụ trong mục biến môi trường/secret của hosting; không đưa giá trị thật vào Git hoặc `appsettings.json`.
- Nếu hosting đặt website sau reverse proxy, cấu hình `ForwardedHeaders__KnownProxies__0` (và các chỉ số tiếp theo) bằng IP của proxy tin cậy. Không cấu hình proxy tùy ý.
- Đặt `ASPNETCORE_ENVIRONMENT=Production`, bật HTTPS và cập nhật `AllowedHosts` theo tên miền thực tế.
- Chính sách mật khẩu mới yêu cầu tối thiểu 12 ký tự, gồm chữ hoa, chữ thường, số và ký tự đặc biệt. Tài khoản hiện hữu không tự bị đổi mật khẩu; cần yêu cầu đặt lại các mật khẩu yếu trước khi mở dịch vụ công khai.


