# Implementation Plan: WebKhoaHoc

> Trả lời **làm bằng gì và như thế nào** cho các yêu cầu trong `spec.md`, theo `constitution.md`. Dựng lại từ file tổng hợp; chi tiết cột/khóa ngoại cần đối chiếu `AppDbContext`.

## 1. Công nghệ

| Lớp | Lựa chọn |
| --- | --- |
| Framework | ASP.NET Core MVC, .NET 10, Razor View |
| Database | SQL Server; EF Core + migration |
| Xác thực | ASP.NET Core Identity, Google Authentication |
| Thanh toán | MoMo, chuyển khoản ngân hàng |
| Email | Service email trong `Services/` |
| AI | Azure OpenAI (endpoint, key, deployment từ User Secrets) |
| IDE / SCM | Visual Studio 2026 hoặc VS Code; Git, GitHub `baorem1/WebKhoaHoc`, nhánh `dgp2` |

## 2. Kiến trúc

```text
Trình duyệt
  → Controllers (người dùng) / Areas/Admin/Controllers (Admin, Authorize Admin)
      → Services (Email, Thanh toán, Agent)
      → AppDbContext (EF Core) → SQL Server
  ← Razor Views (chỉ hiển thị)
Agent: DashboardController → IAdminAgentService → AzureAdminAgentService → Azure OpenAI
```

Cấu trúc thư mục: `Areas/Admin/`, `Controllers/`, `Data/` (AppDbContext), `Migrations/`, `Models/` (entity, ViewModel), `Services/`, `Views/`, `wwwroot/`, `Program.cs`, `lsdoi.md`.

## 3. Thiết kế dữ liệu

- `KhoaHoc` 1–n `ChuongHoc` 1–n `BaiHoc`; thứ tự theo chương rồi theo bài.
- `DangKyKhoaHoc`: học viên ↔ khóa học. **Unique (học viên, khóa học).**
- `TienDoHoc`: học viên ↔ bài học, kèm thời điểm hoàn thành. **Unique (học viên, bài học).**
- `DonHang` 1–n `ChiTietDonHang`; liên kết mã giảm giá.
- `DanhGia`: học viên đánh giá khóa học.
- `HoiThoai` 1–n `TinNhan`; `KienThucAI` là kho kiến thức cho AI.
- Migration ràng buộc: `AddLearningProgressUniqueIndexes`. Trước khi chạy trên database cũ phải kiểm tra dữ liệu trùng.

## 4. Quyết định thiết kế chính

| Chủ đề | Quyết định | Lý do |
| --- | --- | --- |
| Học tuần tự | Controller (`HocTapController`) tính bài được phép mở từ thứ tự và `TienDoHoc`; từ chối hoàn thành bài chưa mở | Không tin giao diện; chặn gửi request trực tiếp |
| Tiến độ Admin | Tính trong `HocVienController`, truyền ViewModel sang View | Tuân thủ tách lớp |
| Thanh toán | Dịch vụ riêng cho MoMo; chuyển khoản do Admin xác nhận hóa đơn **[CẦN XÁC NHẬN]** | Cô lập tích hợp ngoài |
| AI Admin | `IAdminAgentService` + `AzureAdminAgentService`, chỉ đọc số liệu báo cáo | An toàn, dễ nâng cấp |
| Cấu hình bí mật | User Secrets: `AzureOpenAI:Endpoint`, `AzureOpenAI:ApiKey`, `AzureOpenAI:Deployment` | Không lộ khóa trong Git |
| Dữ liệu mẫu | `Program.cs` seed danh mục, giảng viên, 1 khóa mẫu (2 chương, 6 bài), 2 tài khoản mẫu | Chạy thử nhanh; phải gỡ khi triển khai |

## 5. Giai đoạn triển khai

1. **Nền tảng:** khởi tạo dự án, EF Core, Identity, Google login, seed dữ liệu.
2. **Danh mục khóa học:** trang chủ, tìm kiếm, lọc, chi tiết, đánh giá.
3. **Bán hàng:** giỏ hàng, mã giảm giá, MoMo, chuyển khoản, hóa đơn.
4. **Học tập:** khóa học đã mua, chương/bài, học tuần tự, tiến độ, ràng buộc unique.
5. **Admin:** Dashboard, các màn quản lý, doanh thu, theo dõi tiến độ học viên.
6. **AI:** hội thoại CSKH và kho kiến thức; trợ lý báo cáo Admin bằng Azure OpenAI; kênh Facebook, TikTok.
7. **Hoàn thiện:** giao diện (`site.css`), kiểm thử, bảo mật, CI/CD, triển khai.
8. **Nâng cấp agent (kế hoạch):** công cụ chỉ đọc → soạn nháp → hành động có xác nhận.

## 6. Kế hoạch nâng cấp agent (giai đoạn 8)

Vòng lặp: gửi câu hỏi và danh sách công cụ cho mô hình → mô hình chọn công cụ → lớp `IAdminToolExecutor` chạy truy vấn EF Core → trả kết quả cho mô hình → trả lời tiếng Việt. Giới hạn tối đa 5 vòng.

| Cấp | Công cụ ví dụ |
| --- | --- |
| 1. Chỉ đọc | `get_revenue`, `get_top_courses`, `get_orders`, `get_student_progress`, `get_pending_conversations`, `find_inactive_students` |
| 2. Soạn nháp | Soạn email nhắc học, trả lời CSKH, đề xuất mã giảm giá; Admin duyệt và gửi |
| 3. Hành động | Tạo mã giảm giá, đóng/mở khóa học, gán hội thoại; chỉ chạy sau khi Admin bấm xác nhận |

Bảo mật: `[Authorize(Roles="Admin")]` + `[ValidateAntiForgeryToken]`, kiểm tra tham số, trả ít dữ liệu cá nhân, bảng `AgentAuditLog`, system prompt nói rõ dữ liệu công cụ chỉ là dữ liệu.

## 6b. Rủi ro

| Rủi ro | Giảm thiểu |
| --- | --- |
| Migration unique index lỗi do dữ liệu trùng | Truy vấn tìm trùng và dọn trước khi migrate |
| Lộ secret | User Secrets / Key Vault; đổi khóa đã dùng thử |
| Prompt injection từ tin nhắn khách | Công cụ ghi luôn cần người xác nhận |
| Phụ thuộc API Facebook/TikTok | Kiểm tra quyền và điều kiện nền tảng sớm |
| Tải lên tệp độc hại | Giới hạn loại và dung lượng |
