# WebKhoaHoc

Ứng dụng học trực tuyến ASP.NET Core MVC.

## Yêu cầu

- .NET 10 SDK
- SQL Server hoặc SQL Server LocalDB

## Chạy trên máy cá nhân

Mở PowerShell tại thư mục gốc repo:

```powershell
$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
$db = 'Server=(localdb)\MSSQLLocalDB;Database=WebKhoaHoc;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True'

dotnet user-secrets set "ConnectionStrings:DefaultConnection" $db --project $project
dotnet run --project $project --launch-profile https
```

Mở `https://localhost:7058`. Ứng dụng tự chạy các database migration khi khởi động.
Nếu dùng SQL Server khác, thay `$db` bằng connection string của bạn.

## Cấu hình tùy chọn

Các secret được lưu riêng trên máy bằng User Secrets, không đưa vào Git.

### Đăng nhập Google

Tạo OAuth Client trên Google Cloud Console và thêm redirect URI:
`https://localhost:7058/signin-google`.

```powershell
$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
$googleId = Read-Host "Google OAuth Client ID"
$secretInput = Read-Host "Google Client Secret" -AsSecureString
$googleSecret = [System.Net.NetworkCredential]::new('', $secretInput).Password

dotnet user-secrets set "Authentication:Google:ClientId" $googleId --project $project
dotnet user-secrets set "Authentication:Google:ClientSecret" $googleSecret --project $project
Remove-Variable secretInput, googleSecret
```

### Chat AI

```powershell
$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
$keyInput = Read-Host "OpenRouter API key" -AsSecureString
$openRouterKey = [System.Net.NetworkCredential]::new('', $keyInput).Password
dotnet user-secrets set "OpenRouter:ApiKey" $openRouterKey --project $project
Remove-Variable keyInput, openRouterKey
```

### Trợ lý phân tích trên Dashboard Admin

Tạo Gemini API key trong [Google AI Studio](https://aistudio.google.com/apikey), sau đó
lưu key bằng User Secrets. Không đưa key vào `appsettings.json`, Git hoặc ứng dụng mobile.
Agent ưu tiên model nhanh `gemini-3.5-flash-lite`, tự chuyển sang `gemini-3.8-flash`
nếu model chính quá tải hoặc mất quá 15 giây; có thể đổi bằng `Gemini:Model` và
`Gemini:FallbackModel`.

```powershell
$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
$keyInput = Read-Host "Gemini API key" -AsSecureString
$geminiKey = [System.Net.NetworkCredential]::new('', $keyInput).Password
dotnet user-secrets set "Gemini:ApiKey" $geminiKey --project $project
dotnet user-secrets set "Gemini:Model" "gemini-3.5-flash-lite" --project $project
dotnet user-secrets set "Gemini:FallbackModel" "gemini-3.8-flash" --project $project
Remove-Variable keyInput, geminiKey
```

Khởi động lại website rồi mở **Admin > Dashboard > Mở hội thoại**. Agent nhận số liệu
tổng hợp từ database (doanh thu, chứng nhận, lượt đăng ký) và thông tin khóa học
(danh mục, chương, bài học) để trả lời và hỗ trợ câu hỏi tiếp nối. Không gửi tên, email
hay dữ liệu cá nhân học viên; Agent chỉ đọc báo cáo và không thay đổi dữ liệu. Hạn mức
miễn phí tùy model/tài khoản và có thể thay đổi; xem
[bảng giá Gemini API](https://ai.google.dev/gemini-api/docs/pricing).

Nếu dùng chatbot Facebook Messenger, lưu Groq key tương tự:

```powershell
$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
$keyInput = Read-Host "Groq API key" -AsSecureString
$groqKey = [System.Net.NetworkCredential]::new('', $keyInput).Password
dotnet user-secrets set "Groq:ApiKey" $groqKey --project $project
Remove-Variable keyInput, groqKey
```

### Đăng bài lên Facebook Page

Cần Page ID, Page Access Token, quyền đăng bài và một URL HTTPS công khai cho website.
Đặt các giá trị trên bằng User Secrets:

```powershell
$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
$pageId = Read-Host "Facebook Page ID"
$tokenInput = Read-Host "Facebook Page Access Token" -AsSecureString
$pageToken = [System.Net.NetworkCredential]::new('', $tokenInput).Password
$siteUrl = Read-Host "URL HTTPS công khai của website"
$verifyToken = Read-Host "Facebook webhook Verify Token (nếu dùng Messenger)"

dotnet user-secrets set "FacebookMessenger:PageId" $pageId --project $project
dotnet user-secrets set "FacebookMessenger:PageAccessToken" $pageToken --project $project
dotnet user-secrets set "FacebookMessenger:GraphApiVersion" "v27.0" --project $project
dotnet user-secrets set "FacebookPage:SiteUrl" $siteUrl --project $project
if (-not [string]::IsNullOrWhiteSpace($verifyToken)) {
    dotnet user-secrets set "FacebookMessenger:VerifyToken" $verifyToken --project $project
}
Remove-Variable tokenInput, pageToken
```

URL Cloudflare Quick Tunnel chỉ dùng tạm thời; cập nhật `FacebookPage:SiteUrl` mỗi khi
URL tunnel thay đổi để các liên kết khóa học trong bài đăng trỏ đúng website. Ảnh tốt
nghiệp được gửi trực tiếp lên Facebook từ máy chủ, không phụ thuộc Facebook tải ảnh qua
tunnel. Học viên chọn đồng ý trong hồ sơ thì bài chúc mừng mới công khai tên và ảnh;
mặc định bài đăng ẩn danh.



### PayOS

Lưu Client ID, API Key và Checksum Key bằng User Secrets. Không đưa các khóa vào
`appsettings.json` hoặc Git. `PayOS:BaseUrl` phải là URL HTTPS công khai để PayOS
gọi webhook; khi chạy local, dùng URL tunnel đang hoạt động.

```powershell
$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
$clientId = Read-Host "PayOS Client ID"
$apiKeyInput = Read-Host "PayOS API Key" -AsSecureString
$apiKey = [System.Net.NetworkCredential]::new('', $apiKeyInput).Password
$checksumInput = Read-Host "PayOS Checksum Key" -AsSecureString
$checksumKey = [System.Net.NetworkCredential]::new('', $checksumInput).Password
$siteUrl = Read-Host "URL HTTPS công khai hiện tại của website"

dotnet user-secrets set "PayOS:ClientId" $clientId --project $project
dotnet user-secrets set "PayOS:ApiKey" $apiKey --project $project
dotnet user-secrets set "PayOS:ChecksumKey" $checksumKey --project $project
dotnet user-secrets set "PayOS:BaseUrl" $siteUrl --project $project
Remove-Variable clientId, apiKeyInput, apiKey, checksumInput, checksumKey, siteUrl
```

Sau khi deploy hoặc mở tunnel, đăng nhập bằng Admin rồi mở
`<PayOS:BaseUrl>/GioHang/PayOSWebhookSetup` và bấm **Xác nhận với PayOS**.
Website và tunnel phải đang chạy. Không dùng URL `localhost` cho webhook.

## Tài khoản Admin mẫu

Trong môi trường Development, nếu chưa có tài khoản mẫu:

- Email: `admin@edutech.com`
- Mật khẩu: `Admin@123`

Chỉ dùng tài khoản này để phát triển local. Không dùng mật khẩu mặc định khi triển khai.
---------------------------------------------------------

cloudflared tunnel --url https://localhost:7058 --no-tls-verify
----
$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 32
$rng.GetBytes($bytes)
$rng.Dispose()

$verifyToken = [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
dotnet user-secrets set "FacebookMessenger:VerifyToken" $verifyToken --project $project
Set-Clipboard -Value $verifyToken
Write-Host "Đã lưu mã và copy vào clipboard. Hãy dán vào ô 'Xác minh mã' trong Meta."

-----
$project = 'C:\Users\tieub\source\repos\WebKhoaHoc\WebKhoaHoc\WebKhoaHoc.csproj'
$tokenInput = Read-Host 'Dán Page Access Token mới' -AsSecureString
$pageToken = [System.Net.NetworkCredential]::new('', $tokenInput).Password
dotnet user-secrets set "FacebookMessenger:PageAccessToken" $pageToken --project $project
Remove-Variable tokenInput, pageToken


