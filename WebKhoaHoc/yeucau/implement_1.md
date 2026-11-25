# Implementation Log: WebKhoaHoc

> Nhật ký triển khai từ đầu tới hiện tại, ứng với `tasks.md`. Dựng lại từ file tổng hợp dự án (ngày 14/11/2026); **chưa đối chiếu mã nguồn thật và `lsdoi.md`**, nên ngày tháng và chi tiết commit cần bạn bổ sung. Mục `[?]` là chỗ chưa chắc.

## 1. Trạng thái hiện tại

| Hạng mục | Giá trị |
| --- | --- |
| Repository | https://github.com/baorem1/WebKhoaHoc |
| Nhánh hiện tại | `dgp2` |
| Stack | ASP.NET Core MVC (.NET 10), SQL Server, EF Core, Identity |
| Chạy | `dotnet restore`, `dotnet build`, `dotnet run --project WebKhoaHoc\WebKhoaHoc.csproj` |
| Tiến độ tổng | Giai đoạn 1 đến 6 hoàn thành, trừ Facebook/TikTok `[?]`; giai đoạn 7 đến 10 chưa làm |

## 2. Các bước đã thực hiện

### Giai đoạn 1. Nền tảng (T001 đến T007)
Dự án tạo dưới `WebKhoaHoc.slnx`. `AppDbContext` kết nối SQL Server. Identity có `ApplicationUser` và vai trò Admin, thêm đăng nhập Google. Ứng dụng tự `MigrateAsync()` khi khởi động, đồng thời seed dữ liệu mẫu: danh mục `Lập trình Web`, giảng viên `Nguyễn Minh Anh`, khóa `HTML & CSS cơ bản - Học theo lộ trình` (2 chương, 6 bài), tài khoản học viên và Admin mẫu. CSS dùng chung ở `wwwroot/css/site.css`.

### Giai đoạn 2. Danh mục khóa học (T010 đến T015)
Hoàn thành trang chủ, tìm kiếm, lọc theo danh mục / cấp độ / đánh giá, chi tiết khóa học, đăng ký đăng nhập, hồ sơ, đánh giá. Màu tag lọc nằm trong `Views/Home/Index.cshtml` (`.filter-nav .nav-link`, `.active`, `:hover`).

### Giai đoạn 3. Bán hàng (T020 đến T025)
Hoàn thành giỏ hàng, thanh toán MoMo, thanh toán chuyển khoản, email, và mục khóa học đã mua. `[?]` Cách chuyển khoản được xác nhận (tay hay tự động) chưa rõ.

### Giai đoạn 4. Học tập tuần tự (T030 đến T037)
Bài học xếp theo thứ tự chương rồi bài. Bài đầu cấu hình được học thử. Phải hoàn thành bài trước mới mở bài sau; máy chủ chặn request hoàn thành bài phía sau. Tiến độ lưu theo tài khoản và hiển thị phần trăm. Migration `AddLearningProgressUniqueIndexes` thêm hai ràng buộc: không đăng ký trùng khóa học, không trùng tiến độ cho cùng bài.

### Giai đoạn 5. Admin (T040 đến T049)
Có Dashboard và các màn quản lý danh mục, khóa học, chương/bài, giảng viên, học viên, hóa đơn, mã giảm giá, doanh thu, hội thoại CSKH. Trang tiến độ `/Admin/HocVien/TienDo/{khoaHocId}` hiển thị tổng học viên, tổng bài, số người hoàn thành, tiến độ trung bình, biểu đồ và danh sách chi tiết; dữ liệu xử lý trong `HocVienController`.

### Giai đoạn 6. AI (T050 đến T056)
Hội thoại AI cho khách dùng `HoiThoai`, `TinNhan`, `KienThucAI`. Trợ lý Admin ở `/Admin/Dashboard` dùng Azure OpenAI qua `IAdminAgentService` và `AzureAdminAgentService`, trả lời các câu về khóa bán chạy, doanh thu 7 ngày, số đơn, số hội thoại cần xử lý; chỉ đọc, không ghi database. Cấu hình bằng User Secrets; thiếu key thì báo chưa cấu hình. `[?]` Facebook và TikTok (T052, T053) chưa có bằng chứng đã làm.

## 3. Cách xác minh những gì đã làm

```powershell
dotnet build WebKhoaHoc\WebKhoaHoc.csproj
git diff --check
git status
```

Kiểm tra bằng tay:
1. Đăng nhập `student@edutech.com`, mở khóa mẫu: chỉ bài 1 mở, bài sau khóa cho tới khi hoàn thành bài trước.
2. Gửi request đánh dấu hoàn thành bài 3 khi chưa học bài 1: phải bị từ chối.
3. Đăng nhập `admin@edutech.com`, mở `/Admin/HocVien/TienDo/{id}`: số liệu khớp dữ liệu học viên.
4. Mở `/Admin/Dashboard`, hỏi trợ lý "doanh thu 7 ngày qua": có câu trả lời (khi đã cấu hình Azure OpenAI), hoặc báo chưa cấu hình (khi chưa).

Chỉ dùng tài khoản mẫu trong môi trường phát triển.

## 4. Quyết định và vấn đề đã gặp

| Vấn đề | Cách xử lý |
| --- | --- |
| Có thể gửi request đánh dấu hoàn thành bài sau | Kiểm tra thứ tự ở máy chủ trong `HocTapController` |
| Học viên đăng ký trùng, tiến độ trùng | Unique index qua migration |
| Lộ khóa AI | User Secrets, không ghi `appsettings.json` |
| Nhầm với Blazor | Ghi rõ trong tài liệu: khu vực học tập và quản trị dùng Controller + Razor View |

## 5. Việc tiếp theo (theo ưu tiên)

1. T060, T061, T062: kiểm thử luồng chính, test `HocTapController`, kiểm tra dữ liệu trùng trước migration.
2. T063, T064, T065: gỡ secret khỏi `appsettings.json`, giới hạn tệp tải lên, kiểm tra quyền tài liệu.
3. T052, T053: xác nhận và hoàn thiện kênh Facebook, TikTok.
4. T080 đến T083: nâng trợ lý Admin thành agent gọi công cụ chỉ đọc, kèm `AgentAuditLog`.
5. T090 đến T095: đổi tài khoản mẫu và secret, HTTPS, sao lưu, CI/CD trước khi triển khai thật.

## 6. Bạn cần bổ sung

- Ngày, commit và người làm cho từng giai đoạn (lấy từ `lsdoi.md` và `git log`).
- Trạng thái thật của Facebook, TikTok, chuyển khoản, responsive.
- Các thay đổi nhỏ không có trong file tổng hợp.

## 7. Giai đoạn 11: Luật trả lời AI (T100 đến T112)

- `SupportController` gọi `ISupportAiService`; service ghép luật an toàn cố định, luật Admin đang bật theo thứ tự ưu tiên và các bản ghi `KienThucAI` vào system prompt trước khi gọi Azure OpenAI.
- Thêm entity `LuatAI`, `LuatAILichSu`, DbSet và migration `AddLuatAI`.
- `LuatAIService` hỗ trợ tạo, sửa, bật/tắt, đổi thứ tự, giới hạn prompt tối đa 12.000 ký tự, ghi lịch sử và khôi phục phiên bản.
- Thêm seed 3 luật mẫu khi bảng luật trống.
- Thêm khu vực Admin `/Admin/LuatAI` gồm danh sách, tạo, sửa, bật/tắt, đổi thứ tự, xem trước prompt, lịch sử và khôi phục.
- Từ trang `/Admin/ChamSocKhachHang` có liên kết tới màn quản lý luật.
- `LuatAIController` giới hạn bằng `[Authorize(Roles = "Admin")]`; mọi POST có `[ValidateAntiForgeryToken]`.

### Kiểm thử T110/T111

- `dotnet build WebKhoaHoc\WebKhoaHoc.csproj`: thành công.
- Kiểm tra luật tắt không xuất hiện trong prompt xem trước; luật bật xuất hiện theo thứ tự ưu tiên.
- Kiểm tra cập nhật và khôi phục tạo bản ghi lịch sử mới.
- Kiểm tra tin nhắn khách được xem là dữ liệu trong system prompt; luật an toàn được đặt trước luật Admin.
- Kiểm tra người không có role Admin bị chặn khỏi `/Admin/LuatAI` bởi policy của controller.
- Cần kiểm thử thủ công với Azure OpenAI đã cấu hình để xác nhận phản hồi thực tế và thử prompt injection mẫu.
