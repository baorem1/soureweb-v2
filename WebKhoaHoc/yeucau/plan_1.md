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

## 9. Chức năng: Chứng nhận hoàn thành khóa học (US13)

**Mục tiêu:** Tự động cấp chứng nhận khi học viên hoàn thành 100% bài; xem, in, xác thực; Admin quản lý và thu hồi.

**Luồng**
Học viên hoàn thành bài cuối → `HocTapController` xác nhận đủ 100% → `IChungChiService.CapChungChiAsync` tạo bản ghi (nếu chưa có) → học viên mở trang chứng nhận → người ngoài xác thực bằng mã.

**Dữ liệu**
- Bảng mới `ChungChi`: `Id`, `MaChungChi`, `UserId`, `KhoaHocId`, `TenHocVien` (bản sao lúc cấp), `TenKhoaHoc` (bản sao lúc cấp), `NgayHoanThanh`, `NgayCap`, `TrangThai` (HieuLuc / ThuHoi), `LyDoThuHoi`, `NgayThuHoi`.
- **Unique (`UserId`, `KhoaHocId`)** và **unique `MaChungChi`**.
- Lưu bản sao tên học viên và tên khóa học để chứng nhận không đổi khi sửa dữ liệu gốc.
- Migration dự kiến: `AddChungChi`. Bảng mới nên không cần kiểm tra dữ liệu trùng. Học viên đã hoàn thành trước khi có chức năng này cần một bước cấp bổ sung (xem task T147).

**Mã chứng nhận:** dạng `WKH-<năm>-<số thứ tự 6 chữ số>` hoặc chuỗi ngẫu nhiên khó đoán. Nên dùng chuỗi ngẫu nhiên khó đoán thay vì số tăng dần, để người ngoài không dò được chứng nhận của người khác `[CẦN XÁC NHẬN]`.

**Thành phần code**
| Lớp | Thêm / sửa | Việc |
| --- | --- | --- |
| Model | `Models/ChungChi.cs`, `ChungChiViewModel.cs` | Entity, enum trạng thái, ViewModel |
| Data | `AppDbContext` | `DbSet`, hai unique index |
| Service | `Services/IChungChiService.cs`, `ChungChiService.cs` | Cấp (idempotent), sinh mã, lấy chứng nhận, xác thực, thu hồi |
| Điểm kích hoạt | `HocTapController` (nơi đánh dấu hoàn thành bài) | Sau khi hoàn thành bài, nếu đủ 100% thì gọi cấp chứng nhận |
| Controller (người dùng) | `Controllers/ChungChiController.cs` | `Index/{khoaHocId}` xem của mình; `XacThuc/{ma}` công khai |
| View | `Views/ChungChi/Index.cshtml` (mẫu A4 đã thiết kế), `XacThuc.cshtml` | Chứng nhận và trang xác thực |
| Controller (Admin) | `Areas/Admin/Controllers/ChungChiController.cs` | Danh sách, tìm theo mã hoặc tên, thu hồi |
| View (Admin) | `Areas/Admin/Views/ChungChi/` | Giao diện quản lý |
| Giao diện học viên | Trang khóa học đã mua | Nút "Xem chứng nhận" khi đã hoàn thành 100% |

**Quyết định**
| Chủ đề | Quyết định | Lý do |
| --- | --- | --- |
| Thời điểm cấp | Tự động khi máy chủ xác nhận 100% | Constitution 3.1: không tin giao diện |
| Chống cấp trùng | Unique (`UserId`, `KhoaHocId`) + kiểm tra trước khi tạo | Hoàn thành nhiều lần hoặc gọi lặp không tạo bản mới |
| Nội dung chứng nhận | Lưu bản sao tên lúc cấp | Chứng nhận không đổi theo dữ liệu gốc |
| In và PDF | Dùng in của trình duyệt (Lưu thành PDF) | Đơn giản, không thêm thư viện; xuất PDF phía máy chủ để sau |
| Xác thực công khai | Trang chỉ đọc, chỉ tên, khóa học, ngày, trạng thái | Quyền riêng tư |
| Thu hồi | Đổi trạng thái, không xóa bản ghi | Giữ lịch sử, trang xác thực báo "không còn hiệu lực" |

**Bảo mật và quyền:** `[Authorize]` cho trang xem của học viên và kiểm tra chủ sở hữu (`UserId`); Admin dùng `[Authorize(Roles = "Admin")]` và `[ValidateAntiForgeryToken]` cho thu hồi; trang `XacThuc` cho phép ẩn danh nhưng giới hạn tốc độ dò mã nếu cần.

**Rủi ro**
| Rủi ro | Giảm thiểu |
| --- | --- |
| Dò mã để xem chứng nhận người khác | Mã ngẫu nhiên khó đoán; trang xác thực chỉ hiện tối thiểu |
| Cấp nhầm khi tiến độ tính sai | Tính 100% ở máy chủ từ `TienDoHoc`, có kiểm thử |
| Học viên đổi tên sau khi cấp, chứng nhận lệch | Lưu bản sao tên lúc cấp |
| Học viên hoàn thành trước khi có chức năng | Task cấp bổ sung cho học viên cũ |
| Lộ thông tin cá nhân | Không đưa email, số điện thoại lên chứng nhận hay trang xác thực |

**Liên kết với chức năng khác:** sự kiện cấp chứng nhận là điểm kích hoạt "học viên hoàn thành khóa học" của US12 (bài đăng fanpage), chỉ khi học viên đã đồng ý chia sẻ.

**Kiểm tra theo constitution:** 3.1 (kiểm tra ở máy chủ), 3.2 (unique index), 3.3 (quyền truy cập), 2.2 (tách lớp).

## 10. Cập nhật quản lý bài học và khóa học

### Video bài học

- Video upload được lưu tại `App_Data/khoahoc/videos`, không nằm trong `wwwroot`.
- `BaiHoc.VideoUrl` lưu đường dẫn logic `/protected-videos/{fileName}`.
- `HocTapController.Video` kiểm tra người dùng đã mua khóa học, quyền học thử hoặc vai trò Admin trước khi trả file.
- Endpoint trả video hỗ trợ HTTP Range để phát và tua video hiệu quả.
- Upload kiểm tra phần mở rộng, MIME type, chữ ký file và giới hạn 500 MB; lưu file theo streaming.
- Link YouTube cũ tiếp tục được hỗ trợ.

### Thứ tự bài học

- Admin sử dụng action `BaiHocController.Move` để đổi thứ tự bài học trong cùng chương.
- Máy chủ cập nhật trường `ThuTu`; giao diện hiển thị nút đưa bài học lên/xuống.

### Tính toàn vẹn khóa học

- `KhoaHocController` kiểm tra slug trùng khi thêm và sửa.
- Trang danh sách Admin hiển thị số chương/số bài và cảnh báo khóa học thiếu nội dung.
- Không cho xóa khóa học nếu đã có `ChiTietDonHang` hoặc `DangKyKhoaHoc`; dùng trạng thái ẩn để bảo toàn lịch sử.
