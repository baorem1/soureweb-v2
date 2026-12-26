

Môi trường chạy local visual studio tím




## Tài khoản Admin mẫu

Trong môi trường Development, nếu chưa có tài khoản mẫu:

- Email: `admin@edutech.com`
- Mật khẩu: `Admin@123`

Chỉ dùng tài khoản này để phát triển local. Không dùng mật khẩu mặc định khi triển khai.
---------------------------------------------------------
láy host tạm thời
cloudflared tunnel --url https://localhost:7058 --no-tls-verify

----(lấy mã xác minh fb)
$project = 'C:\Users\tieub\source\repos\baorem1\soureweb-v2\WebKhoaHoc\WebKhoaHoc.csproj'
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 32
$rng.GetBytes($bytes)
$rng.Dispose()

$verifyToken = [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
dotnet user-secrets set "FacebookMessenger:VerifyToken" $verifyToken --project $project
Set-Clipboard -Value $verifyToken
Write-Host "Đã lưu mã và copy vào clipboard. Hãy dán vào ô 'Xác minh mã' trong Meta."

-----(secset 3 fb)
$project = 'C:\Users\tieub\source\repos\baorem1\soureweb-v2\WebKhoaHoc\WebKhoaHoc.csproj'
$tokenInput = Read-Host 'Dán Page Access Token mới' -AsSecureString
$pageToken = [System.Net.NetworkCredential]::new('', $tokenInput).Password
dotnet user-secrets set "FacebookMessenger:PageAccessToken" $pageToken --project $project
Remove-Variable tokenInput, pageToken

--payos
lay hót
https://localhost:7058/GioHang/PayOSWebhookSetup
--setup host
$project = 'C:\Users\tieub\source\repos\baorem1\soureweb-v2\WebKhoaHoc\WebKhoaHoc.csproj'
dotnet user-secrets set "PayOS:BaseUrl" "https://realm-bass-referral-attempt.trycloudflare.com" --project $project
--ytb
$project = 'C:\Users\tieub\source\repos\baorem1\soureweb-v2\WebKhoaHoc\WebKhoaHoc.csproj'
dotnet user-secrets set "YouTubeOAuth:ClientId" "<Client ID>" --project $project
dotnet user-secrets set "YouTubeOAuth:ClientSecret" "<Client Secret>" --project $project
dotnet user-secrets set "Gemini:ApiKey" "<Gemini API key>" --project $project

--kết nối SQL
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=WebKhoaHoc;Trusted_Connection=True;TrustServerCertificate=True;" --project "C:\Users\tieub\source\repos\baorem1\soureweb-v2\WebKhoaHoc\WebKhoaHoc.csproj"


--mobile 
--dart-define=API_BASE_URL=https://titanium-safe-composer-conditioning.trycloudflare.com --dart-define=GOOGLE_SERVER_CLIENT_ID=607132284189-nl0vntkv4v89sbark2ktkevsgluc7uvc.apps.googleusercontent.com



