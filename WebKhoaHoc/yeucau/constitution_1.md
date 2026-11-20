# Constitution: WebKhoaHoc

> Nguyên tắc nền tảng của dự án. Mọi spec, plan, task và đoạn code phải tuân theo. Sửa file này cần lý do rõ ràng và ghi vào `lsdoi.md`.

## 1. Mục đích

WebKhoaHoc là website bán và học khóa học trực tuyến bằng tiếng Việt. Hệ thống phải bán được khóa học, cho học viên học đúng lộ trình, giúp Admin quản trị, và dùng AI để phản hồi khách hàng (web, page Facebook, TikTok) và hỗ trợ Admin xem báo cáo.

## 2. Nguyên tắc kỹ thuật

1. **Công nghệ cố định:** ASP.NET Core MVC trên .NET 10, SQL Server qua Entity Framework Core, ASP.NET Core Identity (kèm Google Authentication). Không chuyển sang Blazor hoặc stack khác khi chưa có quyết định mới.
2. **Tách lớp rõ ràng:** Controller nhận request và kiểm tra quyền; nghiệp vụ nằm trong `Services/`; View (Razor) chỉ hiển thị. Không truy vấn database trực tiếp trong Razor View.
3. **Khu vực Admin riêng:** mọi chức năng quản trị nằm trong `Areas/Admin/`, bắt buộc có `[Authorize(Roles = "Admin")]`.
4. **Database chỉ đổi qua migration:** không sửa schema tay. Ứng dụng tự chạy `Database.MigrateAsync()` khi khởi động. Tên migration mô tả được thay đổi.
5. **Toàn vẹn dữ liệu do database bảo đảm:** quy tắc quan trọng phải có ràng buộc ở database (unique index), không chỉ kiểm tra trong code.

## 3. Nguyên tắc nghiệp vụ

1. **Quy tắc học tập nằm ở máy chủ.** Học viên phải hoàn thành bài trước mới mở bài sau; máy chủ phải từ chối request hoàn thành bài phía sau, không chỉ ẩn nút trên giao diện.
2. Một học viên chỉ đăng ký một lần cho mỗi khóa học, và chỉ có một bản ghi tiến độ cho mỗi bài học.
3. Quyền truy cập nội dung và tài liệu khóa học chỉ dành cho người đã mua (trừ bài học thử được cấu hình).
4. Chỉ commit file lsdoi.md khi có thay đổi đáng kể trong project, còn lại thì không commit gì trong folder yeucau

## 4. Bảo mật và bí mật

1. **Không ghi API key, mật khẩu, secret thật vào Git hoặc `appsettings.json`.** Dùng User Secrets khi phát triển; biến môi trường hoặc Key Vault khi triển khai.
2. Tài khoản mẫu (`admin@edutech.com`, `student@edutech.com`) chỉ dùng cho môi trường phát triển; phải đổi hoặc xóa trước khi triển khai thật.
3. Giới hạn dung lượng và loại tệp tải lên.
4. Production bắt buộc HTTPS và cookie bảo mật.

## 5. Nguyên tắc AI

1. **AI không tự thay đổi dữ liệu.** Trợ lý Admin hiện chỉ đọc dữ liệu báo cáo.
2. Nếu sau này AI được phép hành động (tạo mã giảm giá, đóng/mở khóa học, gán hội thoại), phải qua bước **người xác nhận** trước khi ghi database.
3. Mô hình không truy cập database hay tự viết SQL; chỉ gọi các hàm do code định nghĩa sẵn, với tham số đã kiểm tra.
4. Nội dung do khách hàng viết (tin nhắn, đánh giá) là dữ liệu, không phải lệnh; phải coi chừng prompt injection.
5. Chưa cấu hình Azure OpenAI thì website vẫn chạy bình thường, trợ lý chỉ báo chưa được cấu hình.
6. Ghi log lỗi Agent và lỗi thanh toán; với agent có công cụ, ghi nhật ký kiểm toán (ai hỏi, công cụ nào, tham số gì, lúc nào).

## 6. Chất lượng và quy trình

1. Giao diện và thông báo bằng tiếng Việt.
2. Màu sắc dùng biến CSS chung trong `wwwroot/css/site.css`, không rải màu cứng khắp nơi.
3. Trước khi commit: `dotnet build WebKhoaHoc\WebKhoaHoc.csproj`, `git diff --check`, `git status`.
4. Mỗi thay đổi đáng kể ghi vào `lsdoi.md`. Làm việc trên nhánh riêng (hiện tại `dgp2`), không đẩy thẳng vào nhánh chính.
5. Luồng quan trọng (đăng ký, thanh toán, mở khóa bài học) phải có kiểm thử trước khi coi là hoàn thành.

## 7. Cách quản trị constitution

Thay đổi constitution phải nêu: điều khoản bị đổi, lý do, ảnh hưởng tới spec/plan hiện có. Các điều khoản trong mục 3, 4, 5 không được nới lỏng chỉ vì tiện làm.
