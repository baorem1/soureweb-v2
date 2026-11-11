# WebKhoaHoc - hướng dẫn chạy và kiểm thử Facebook Messenger

Tài liệu này hướng dẫn chạy website trên máy Windows và kiểm thử chatbot Facebook Messenger trong môi trường phát triển.

## Yêu cầu

- .NET 10 SDK.
- SQL Server/SQL Server Express và cơ sở dữ liệu mà ứng dụng sử dụng.
- Một Facebook Page, Meta App đã bật Messenger và quyền Page phù hợp.
- API key Groq để chatbot Messenger tạo câu trả lời.
- `cloudflared` hoặc một dịch vụ tunnel tương đương để Meta gọi webhook trên máy local.

> Meta không thể truy cập `localhost`. Chỉ chạy website là chưa đủ để nhận tin nhắn từ Facebook; webhook cần một URL HTTPS công khai.

## Cấu hình bí mật cục bộ

Mở PowerShell tại thư mục repository:

```powershell
Set-Location 'C:\Users\tieub\source\repos\WebKhoaHoc'
$project = '.\WebKhoaHoc\WebKhoaHoc.csproj'
```

Lưu API key Groq, thông tin ứng dụng Meta và thông tin Page vào User Secrets. Thay các giá trị trong dấu `<...>` bằng giá trị của bạn; không thêm dấu ngoặc nhọn:

```powershell
dotnet user-secrets set "Groq:ApiKey" "<GROQ_API_KEY>" --project $project

dotnet user-secrets set "FacebookMessenger:PageId" "<FACEBOOK_PAGE_ID>" --project $project
dotnet user-secrets set "FacebookMessenger:PageAccessToken" "<PAGE_ACCESS_TOKEN>" --project $project
dotnet user-secrets set "FacebookMessenger:GraphApiVersion" "v23.0" --project $project
dotnet user-secrets set "FacebookMessenger:AppSecret" "<META_APP_SECRET>" --project $project
dotnet user-secrets set "FacebookMessenger:VerifyToken" "<CHUOI_BI_MAT_TU_TAO>" --project $project
dotnet user-secrets set "FacebookMessenger:EnableAutoReply" "true" --project $project
```

`VerifyToken` là chuỗi tự đặt, ví dụ một chuỗi ngẫu nhiên dài; chuỗi này phải giống hệt giá trị nhập trong cấu hình webhook của Meta. Nó khác với App Secret và Page Access Token.

Nếu website hoặc model cần tạo liên kết quay về trang web, đặt URL công khai của website:

```powershell
dotnet user-secrets set "FacebookMessenger:PublicBaseUrl" "https://<DOMAIN-HOAC-TUNNEL>" --project $project
```

Nếu cần kiểm tra tên các khóa đã lưu, chạy:

```powershell
dotnet user-secrets list --project $project
```

Lệnh này hiển thị cả giá trị bí mật trên màn hình; không chụp/gửi kết quả và không đưa vào Git.

### Cơ sở dữ liệu

Ứng dụng dùng SQL Server. Kiểm tra connection string `DefaultConnection` trong cấu hình môi trường của bạn; không đưa thông tin đăng nhập cơ sở dữ liệu thật vào README hoặc commit. Khi khởi động, ứng dụng tự chạy EF Core migrations.

## Chạy website

```powershell
dotnet run --project $project --launch-profile https
```

Profile `https` mở:

- `https://localhost:7058`
- `http://localhost:5050`

Giữ cửa sổ PowerShell chạy ứng dụng mở để xem log. Dùng cổng HTTPS `7058` cho tunnel để tránh middleware HTTPS chuyển hướng request webhook sang cổng local không được tunnel công khai.

## Tạo URL webhook công khai cho máy local

Trong một cửa sổ PowerShell khác, chạy:

```powershell
cloudflared tunnel --protocol http2 --url https://localhost:7058 --no-tls-verify
```

`--no-tls-verify` chỉ bỏ kiểm tra chứng chỉ HTTPS ở kết nối giữa `cloudflared` và chứng chỉ phát triển local. Kết nối từ Meta đến URL tunnel vẫn dùng HTTPS. Lệnh sẽ in ra một URL công khai dạng `https://<ten-ngau-nhien>.trycloudflare.com`. Giữ cửa sổ tunnel mở trong khi kiểm thử.

Webhook callback URL cần nhập trong Meta:

```text
https://<ten-ngau-nhien>.trycloudflare.com/webhooks/facebook
```

Thiết lập **Verify Token** trong Meta bằng đúng giá trị `FacebookMessenger:VerifyToken`. Nếu URL tunnel thay đổi sau khi chạy lại, hãy cập nhật callback URL và `FacebookMessenger:PublicBaseUrl`.

Trong Meta App Dashboard:

1. Thêm/bật sản phẩm Messenger.
2. Cấu hình webhook callback URL và Verify Token ở trên.
3. Đăng ký Page cần kiểm thử với ứng dụng và chọn trường sự kiện `messages`.
4. Đảm bảo Page ID và Page Access Token trong User Secrets thuộc đúng Page.
5. Khi app còn ở chế độ Development, dùng tài khoản có vai trò phù hợp trong Meta App/Page để kiểm thử. Gửi cho khách thật có thể cần quyền `pages_messaging` được Meta duyệt.

### Kiểm tra bước xác minh webhook

Thay URL và token bằng giá trị hiện tại:

```powershell
$baseUrl = 'https://<ten-ngau-nhien>.trycloudflare.com'
$verifyToken = '<CHUOI_BI_MAT_TU_TAO>'
Invoke-WebRequest "$baseUrl/webhooks/facebook?hub.mode=subscribe&hub.verify_token=$verifyToken&hub.challenge=12345"
```

Nếu cấu hình đúng, response body là `12345`. Nếu nhận `403`, kiểm tra Verify Token. Nếu không kết nối được, kiểm tra ứng dụng và tunnel còn chạy, URL có đúng `/webhooks/facebook` không.

## Gửi tin nhắn thử và xem log

1. Mở Page trên Facebook bằng một tài khoản được phép kiểm thử.
2. Gửi **một tin nhắn văn bản** cho Page.
3. Xem log trong cửa sổ `dotnet run`:
   - Webhook được nhận khi có log `Received Facebook Messenger webhook event`.
   - Groq được gọi qua `api.groq.com`; phản hồi HTTP `200` nghĩa là API AI đã tạo câu trả lời.
   - Bot gửi tin qua `graph.facebook.com/.../messages`. Chỉ khi API này thành công thì Messenger mới nhận câu trả lời.
4. Sau khi xác nhận tin nhắn chữ hoạt động, mới thử gửi ảnh JPEG, PNG hoặc WebP (tối đa 5 MB).

## Chẩn đoán nhanh

| Dấu hiệu | Kiểm tra |
|---|---|
| Không có log webhook | Tunnel đang mở không, callback URL có đúng không, Meta đã đăng ký Page và trường `messages` chưa. |
| Webhook trả `403` khi xác minh | `FacebookMessenger:VerifyToken` phải trùng chính xác với token trong Meta. |
| Webhook trả `401` khi nhận sự kiện | Kiểm tra `FacebookMessenger:AppSecret`; chữ ký webhook được xác thực bằng App Secret. |
| Không có cấu hình Groq | Lưu `Groq:ApiKey` bằng User Secrets và khởi động lại ứng dụng. |
| Groq trả `401`/`429` | Kiểm tra API key, quyền model và giới hạn/quota tài khoản Groq. |
| Groq `200` nhưng Facebook Send API trả lỗi | AI đã tạo câu trả lời nhưng Meta từ chối gửi. Kiểm tra Page Access Token, quyền của app, cửa sổ cho phép nhắn tin và thông báo/hạn chế từ Meta. |
| `code 10`, `error_subcode 1893063` | Phản hồi Meta cho biết cuộc trò chuyện tạm thời bị hạn chế gửi tin. Đây không phải lỗi Groq; lưu `fbtrace_id` và liên hệ Meta Support nếu còn tiếp diễn. |
| Gửi ảnh không được | Chỉ JPEG/PNG/WebP tối đa 5 MB; kiểm tra webhook có tải được ảnh từ Facebook CDN và Groq/model hiện tại có hỗ trợ ảnh không. |

Không gửi lặp lại nhiều tin để thử khi Meta đang từ chối gửi. Mã HTTP `200` từ Groq không đồng nghĩa tin nhắn đã được gửi tới Facebook.

## Khác biệt giữa chatbot website và Messenger

- Chatbot trên website dùng OpenRouter (`OpenRouter:ApiKey`).
- Chatbot Messenger dùng Groq (`Groq:ApiKey`).
- Azure OpenAI, nếu được cấu hình, chỉ dùng cho tính năng **Hỏi Agent** trên Dashboard Admin; không dùng để trả lời Messenger.

## Bảo mật

- Không commit API key, Page Access Token, App Secret, Verify Token hoặc connection string chứa mật khẩu.
- Ưu tiên User Secrets khi phát triển local; dùng secret manager/biến môi trường trên máy chủ triển khai.
- Nếu một key/token từng bị dán vào chat, log công khai hoặc Git, hãy thu hồi và tạo giá trị mới.
