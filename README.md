cloudflared tunnel --protocol http2 --url https://localhost:7058 --no-tls-verify


mxm 

$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
$verifyToken = [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+','-').Replace('/','_')
dotnet user-secrets set "FacebookMessenger:VerifyToken" $verifyToken --project $project
$verifyToken

`VerifyToken` phải trùng với token cấu hình trong Meta Webhooks. Mỗi máy dùng
webhook riêng cần cấu hình token tương ứng; User Secrets không được đẩy lên Git.

## Chạy Google và chat AI

Mỗi máy chạy một lần trong PowerShell ở thư mục gốc repo. User Secrets được lưu
riêng trên từng máy và không được đẩy lên Git; nhập connection string và thông
tin xác thực của chính bạn khi được hỏi:

```powershell
$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
$db = 'Server=(localdb)\MSSQLLocalDB;Database=WebKhoaHoc;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True'

$google = Read-Host "Google Client Secret"
$openRouter = Read-Host "OpenRouter API key"
$groq = Read-Host "Groq API key"

dotnet user-secrets set "ConnectionStrings:DefaultConnection" $db --project $project
dotnet user-secrets set "Authentication:Google:ClientSecret" $google --project $project
dotnet user-secrets set "OpenRouter:ApiKey" $openRouter --project $project
dotnet user-secrets set "Groq:ApiKey" $groq --project $project
```

Chạy ứng dụng. Google cần callback `https://localhost:7058/signin-google`.
Chat trên web dùng OpenRouter; Groq dùng cho Facebook Messenger. Hỏi AI một
câu cụ thể để thử (chỉ gửi lời chào thì không gọi API).
