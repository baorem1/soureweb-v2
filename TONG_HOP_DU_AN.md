# Tổng hợp dự án WebKhoaHoc

## 1. Thông tin chung

- **Tên dự án:** WebKhoaHoc
- **Loại ứng dụng:** Website bán và học khóa học trực tuyến
- **Framework:** ASP.NET Core MVC trên .NET 10
- **Database:** SQL Server thông qua Entity Framework Core
- **Xác thực:** ASP.NET Core Identity, Google Authentication
- **Thanh toán:** MoMo và chuyển khoản ngân hàng
- **Ngôn ngữ giao diện:** Tiếng Việt
- **Git branch hiện tại:** `dgp2`
- **Repository:** https://github.com/baorem1/WebKhoaHoc

> Workspace hiện có các View MVC trong thư mục `Views`. Không nhầm với Blazor; khu vực học tập và quản trị đang dùng Controller + Razor View.

## 2. Cách chạy dự án

### Yêu cầu

- .NET 10 SDK
- SQL Server hoặc SQL Server Express
- Visual Studio 2026 hoặc Visual Studio Code
- Database đúng theo connection string

### Chạy bằng Visual Studio

1. Mở `WebKhoaHoc.slnx`.
2. Kiểm tra connection string trong `appsettings.json` hoặc User Secrets.
3. Chọn project `WebKhoaHoc` làm Startup Project.
4. Nhấn `F5` hoặc `Ctrl + F5`.

### Chạy bằng PowerShell

```powershell
dotnet restore
dotnet build
dotnet run --project WebKhoaHoc\WebKhoaHoc.csproj
```

Ứng dụng tự chạy `Database.MigrateAsync()` khi khởi động.

## 3. Cấu trúc thư mục chính

```text
WebKhoaHoc/
├── Areas/Admin/             Khu vực quản trị
│   ├── Controllers/         Controller Admin
│   └── Views/               Giao diện Admin
├── Controllers/             Controller phía người dùng
├── Data/                    AppDbContext
├── Migrations/              EF Core migrations
├── Models/                  Entity và ViewModel
├── Services/                Email, thanh toán, Agent
├── Views/                   Razor Views phía người dùng
├── wwwroot/                 CSS, JavaScript, hình ảnh, file upload
├── Program.cs               Cấu hình ứng dụng và seed dữ liệu
├── appsettings.json         Cấu hình không chứa secret mới
└── lsdoi.md                 Lịch sử các thay đổi đã thực hiện
```

## 4. Các chức năng đã có

### Người dùng

- Trang chủ và tìm kiếm khóa học.
- Lọc khóa học theo danh mục, cấp độ và đánh giá.
- Xem chi tiết khóa học.
- Đăng ký, đăng nhập, đăng nhập Google.
- Quản lý hồ sơ cá nhân.
- Xem khóa học đã mua.
- Giỏ hàng và thanh toán.
- Thanh toán MoMo.
- Thanh toán chuyển khoản.
- Đánh giá khóa học.
- Hỗ trợ khách hàng và hội thoại AI.

### Học tập tuần tự

- Khóa học được chia thành chương và bài học.
- Bài học được sắp xếp theo thứ tự chương và thứ tự bài.
- Bài đầu tiên có thể cấu hình học thử.
- Người học phải hoàn thành bài trước để mở bài tiếp theo.
- Không thể đánh dấu hoàn thành bài phía sau bằng cách gửi request trực tiếp.
- Sau khi hoàn thành bài, hệ thống chuyển sang bài tiếp theo.
- Tiến độ được lưu theo tài khoản người học.
- Hiển thị phần trăm tiến độ khóa học.

### Admin

- Dashboard doanh thu, đơn hàng, học viên và đánh giá.
- Quản lý danh mục.
- Quản lý khóa học.
- Quản lý chương học và bài học.
- Quản lý giảng viên.
- Quản lý học viên.
- Quản lý hóa đơn.
- Quản lý mã giảm giá.
- Quản lý doanh thu.
- Quản lý hội thoại CSKH.
- Theo dõi tiến độ học viên bằng biểu đồ và danh sách chi tiết.
- Trợ lý báo cáo Admin sử dụng Azure OpenAI.

## 5. Trang tiến độ Admin

Đường dẫn:

```text
/Admin/HocVien/TienDo/{khoaHocId}
```

Hiển thị:

- Tổng số học viên.
- Tổng số bài học.
- Số học viên đã hoàn thành khóa học.
- Tiến độ trung bình.
- Biểu đồ phần trăm tiến độ từng học viên.
- Số bài đã hoàn thành của từng học viên.
- Bài học gần nhất và thời gian hoàn thành.

Dữ liệu được xử lý trong `HocVienController`, không truy vấn trực tiếp database trong Razor View.

## 6. Trợ lý Admin Azure OpenAI

Đường dẫn sử dụng:

```text
/Admin/Dashboard
```

Agent hỗ trợ hỏi đáp báo cáo, ví dụ:

- Khóa học nào bán chạy nhất trong kỳ này?
- Doanh thu trong 7 ngày qua là bao nhiêu?
- Có bao nhiêu đơn hàng?
- Có bao nhiêu hội thoại cần nhân viên xử lý?

Agent hiện chỉ đọc dữ liệu báo cáo và không tự động thay đổi database.

### Cấu hình bằng User Secrets

Không ghi API key vào Git hoặc `appsettings.json`.

Tạo API key trong [Google AI Studio](https://aistudio.google.com/apikey), sau đó lưu
bằng `Gemini:ApiKey` trong User Secrets. Dashboard ưu tiên `gemini-3.5-flash-lite`
và tự chuyển sang `gemini-3.8-flash` khi model chính quá tải; xem hướng dẫn nhập key
an toàn trong `README.md`.

Các file liên quan:

```text
Services/IAdminAgentService.cs
Services/GeminiAdminAgentService.cs
Areas/Admin/Controllers/DashboardController.cs
Areas/Admin/Views/Dashboard/Index.cshtml
```

Nếu chưa cấu hình key, website vẫn chạy bình thường nhưng Agent sẽ thông báo chưa được cấu hình.

## 7. Dữ liệu mẫu

Khi ứng dụng chạy, `Program.cs` tạo dữ liệu mẫu nếu chưa tồn tại:

- Danh mục: `Lập trình Web`.
- Giảng viên: `Nguyễn Minh Anh`.
- Khóa học: `HTML & CSS cơ bản - Học theo lộ trình`.
- Khóa học mẫu gồm 2 chương và 6 bài học.
- Tài khoản học viên mẫu:

```text
Email: student@edutech.com
Mật khẩu: Student@123
```

Tài khoản Admin mẫu:

```text
Email: admin@edutech.com
Mật khẩu: Admin@123
```

> Chỉ dùng các tài khoản mẫu trong môi trường phát triển. Khi triển khai thật cần đổi hoặc xóa các tài khoản này.

## 8. Database và migration

Các entity chính:

- `ApplicationUser`
- `KhoaHoc`
- `ChuongHoc`
- `BaiHoc`
- `DangKyKhoaHoc`
- `TienDoHoc`
- `DonHang`
- `ChiTietDonHang`
- `DanhGia`
- `HoiThoai`
- `TinNhan`
- `KienThucAI`

Ràng buộc dữ liệu đã thêm:

- Một học viên không được đăng ký cùng một khóa học nhiều lần.
- Một học viên không được có nhiều tiến độ cho cùng một bài học.

Migration liên quan:

```text
AddLearningProgressUniqueIndexes
```

Tạo migration mới:

```powershell
dotnet ef migrations add TenMigrationMoi --project WebKhoaHoc\WebKhoaHoc.csproj --output-dir Migrations
```

## 9. Màu sắc giao diện

File CSS dùng chung:

```text
wwwroot/css/site.css
```

Một số biến màu chính:

```css
--site-text: #172b4d;
--site-text-secondary: #526173;
--site-text-muted: #64748b;
--site-link: #1d4ed8;
--site-border: #dbe3ef;
```

Màu các tag lọc khóa học nằm trong:

```text
Views/Home/Index.cshtml
```

Selector chính:

```css
.filter-nav .nav-link
.filter-nav .nav-link.active
.filter-nav .nav-link:hover
```

## 10. Các việc nên làm tiếp theo

### Ưu tiên cao

- [ ] Kiểm thử toàn bộ luồng đăng ký, thanh toán và mở khóa bài học.
- [ ] Thêm test tự động cho `HocTapController`.
- [ ] Kiểm tra dữ liệu trùng trước khi chạy migration unique index trên database cũ.
- [ ] Không để secret thật trong `appsettings.json`.
- [ ] Giới hạn dung lượng và loại file upload.
- [ ] Kiểm tra quyền truy cập tài liệu của khóa học.

### Ưu tiên trung bình

- [ ] Thêm nút bài trước và bài tiếp theo.
- [ ] Thêm quiz sau mỗi chương.
- [ ] Thêm chứng chỉ khi hoàn thành khóa học.
- [ ] Cho phép Admin lọc tiến độ theo học viên và khóa học.
- [ ] Thêm xuất báo cáo tiến độ ra Excel hoặc PDF.
- [ ] Bổ sung logging cho lỗi thanh toán và lỗi Agent.

### Ưu tiên triển khai thật

- [ ] Đổi mật khẩu tài khoản mẫu.
- [ ] Đổi toàn bộ API key và secret đang dùng thử.
- [ ] Kiểm tra HTTPS và cookie bảo mật.
- [ ] Cấu hình Azure OpenAI bằng biến môi trường hoặc Key Vault.
- [ ] Sao lưu database.
- [ ] Thiết lập CI/CD trên GitHub Actions.

## 11. Quy trình Git đề xuất

```powershell
git status
git add .
git commit -m "Mo ta thay doi"
git push origin dgp2
```

Trước khi commit nên kiểm tra:

```powershell
dotnet build WebKhoaHoc\WebKhoaHoc.csproj
git diff --check
git status
```

## 12. File ghi lịch sử thay đổi

Lịch sử thay đổi chi tiết đang được lưu tại:

```text
lsdoi.md
```
