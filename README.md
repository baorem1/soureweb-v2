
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
dotnet user-secrets set "PayOS:BaseUrl" "https://entrepreneur-nokia-numerous-processes.trycloudflare.com" --project $project
--ytb
$project = 'C:\Users\tieub\source\repos\WebKhoaHoc\WebKhoaHoc\WebKhoaHoc.csproj'
dotnet user-secrets set "YouTubeOAuth:ClientId" "<Client ID>" --project $project
dotnet user-secrets set "YouTubeOAuth:ClientSecret" "<Client Secret>" --project $project
dotnet user-secrets set "Gemini:ApiKey" "<Gemini API key>" --project $project

YouTube OAuth setup:
- Add `https://localhost:7058/admin/youtube/oauth-callback` to the OAuth client's authorized redirect URIs.
- The site requests `youtube.upload` for uploads and `youtube.force-ssl` for channel video/comment management and replies.
- After changing scopes, disconnect the old connection and authorize again so Google grants the new permissions.
- Gemini auto-reply is opt-in in Admin > YouTube, disabled by default, and capped at 20 attempted replies per UTC day. It only processes comments created after it is enabled.
- The Gemini service uses `Gemini:Model` when configured; otherwise it uses the app's `gemini-3.5-flash-lite` default.
- Never paste OAuth client secrets or Gemini API keys into chat, screenshots, source control, or public configuration. If a secret was exposed, rotate it in its provider console and update User Secrets.

