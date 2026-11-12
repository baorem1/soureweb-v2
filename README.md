cloudflared tunnel --protocol http2 --url https://localhost:7058 --no-tls-verify


mxm 

$project = 'C:\Users\tieub\source\repos\WebKhoaHoc\WebKhoaHoc\WebKhoaHoc.csproj'
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
$verifyToken = [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+','-').Replace('/','_')
dotnet user-secrets set "FacebookMessenger:VerifyToken" $verifyToken --project $project
$verifyToken
