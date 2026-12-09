# Tasks: WebKhoaHoc

> Danh sách việc theo thứ tự phụ thuộc, nhóm theo user story trong `spec.md`. `[x]` = đã làm theo file tổng hợp; `[ ]` = chưa làm. `[P]` = có thể làm song song. `[?]` = cần đối chiếu mã nguồn.

## Giai đoạn 1. Nền tảng

- [x] T001 Tạo giải pháp `WebKhoaHoc.slnx` ASP.NET Core MVC .NET 10
- [x] T002 Tạo `AppDbContext`, kết nối SQL Server, cấu hình connection string / User Secrets
- [x] T003 Cấu hình ASP.NET Core Identity (`ApplicationUser`, vai trò Admin)
- [x] T004 Thêm đăng nhập Google
- [x] T005 `Program.cs`: tự chạy `Database.MigrateAsync()` khi khởi động
- [x] T006 `Program.cs`: seed danh mục, giảng viên, khóa học mẫu (2 chương, 6 bài), tài khoản mẫu
- [x] T007 Thiết lập `wwwroot/css/site.css` với biến màu chung

## Giai đoạn 2. Danh mục khóa học (US1, US2, US5)

- [x] T010 Entity và migration: `KhoaHoc`, `ChuongHoc`, `BaiHoc`, danh mục, giảng viên
- [x] T011 Trang chủ và tìm kiếm khóa học
- [x] T012 Lọc theo danh mục, cấp độ, đánh giá (tag `.filter-nav` trong `Views/Home/Index.cshtml`)
- [x] T013 Trang chi tiết khóa học
- [x] T014 Đăng ký / đăng nhập, hồ sơ cá nhân
- [x] T015 Đánh giá khóa học (`DanhGia`)

## Giai đoạn 3. Bán hàng (US3)

- [x] T020 Entity: `DonHang`, `ChiTietDonHang`, mã giảm giá
- [x] T021 Giỏ hàng
- [x] T022 Thanh toán MoMo
- [x] T023 Thanh toán chuyển khoản
- [x] T024 Dịch vụ email
- [x] T025 Mục "khóa học đã mua" sau thanh toán

## Giai đoạn 4. Học tập (US4)

- [x] T030 Entity `DangKyKhoaHoc`, `TienDoHoc`
- [x] T031 `HocTapController`: sắp bài theo thứ tự chương, bài
- [x] T032 Học thử bài đầu tiên (cấu hình được)
- [x] T033 Khóa bài sau cho tới khi hoàn thành bài trước
- [x] T034 Máy chủ từ chối hoàn thành bài chưa mở
- [x] T035 Chuyển sang bài kế tiếp sau khi hoàn thành
- [x] T036 Hiển thị phần trăm tiến độ
- [x] T037 Migration `AddLearningProgressUniqueIndexes` (unique đăng ký, unique tiến độ)

## Giai đoạn 5. Admin (US7, US9, US10)

- [x] T040 Dashboard: doanh thu, đơn hàng, học viên, đánh giá
- [x] T041 Quản lý danh mục
- [x] T042 Quản lý khóa học, chương, bài học
- [x] T043 Quản lý giảng viên
- [x] T044 Quản lý học viên
- [x] T045 Quản lý hóa đơn
- [x] T046 Quản lý mã giảm giá
- [x] T047 Quản lý doanh thu
- [x] T048 Quản lý hội thoại CSKH
- [x] T049 Trang tiến độ `/Admin/HocVien/TienDo/{khoaHocId}` với biểu đồ và danh sách chi tiết

## Giai đoạn 6. AI (US6, US8)

- [x] T050 Entity `HoiThoai`, `TinNhan`, `KienThucAI`
- [x] T051 Hỗ trợ khách hàng và hội thoại AI trên web
- [ ] T052 [?] Phản hồi AI trên page Facebook
- [ ] T053 [?] Phản hồi AI trên TikTok
- [x] T054 `IAdminAgentService` + `AzureAdminAgentService`
- [x] T055 Ô hỏi đáp trợ lý trên `Areas/Admin/Views/Dashboard/Index.cshtml`
- [x] T056 Cấu hình Azure OpenAI bằng User Secrets; báo "chưa cấu hình" khi thiếu key

## Giai đoạn 7. Việc còn lại: ưu tiên cao

- [ ] T060 Kiểm thử toàn bộ luồng đăng ký, thanh toán, mở khóa bài học
- [ ] T061 Test tự động cho `HocTapController`
- [ ] T062 Kiểm tra dữ liệu trùng trước khi migrate unique index trên database cũ
- [ ] T063 Gỡ secret thật khỏi `appsettings.json`
- [ ] T064 Giới hạn dung lượng và loại tệp tải lên
- [ ] T065 Kiểm tra quyền truy cập tài liệu của khóa học

## Giai đoạn 8. Việc còn lại: ưu tiên trung bình

- [ ] T070 [P] Nút bài trước / bài tiếp theo
- [ ] T071 [P] Quiz sau mỗi chương
- [ ] T072 [P] Chứng chỉ khi hoàn thành khóa học
- [ ] T073 [P] Admin lọc tiến độ theo học viên và khóa học
- [ ] T074 [P] Xuất báo cáo tiến độ ra Excel hoặc PDF
- [ ] T075 Logging lỗi thanh toán và lỗi Agent

## Giai đoạn 9. Nâng cấp agent

- [ ] T080 Tách `AzureAdminAgentService` thành vòng lặp agent + `IAdminToolExecutor`
- [ ] T081 Công cụ chỉ đọc: `get_revenue`, `get_top_courses`, `get_pending_conversations`
- [ ] T082 Bảng `AgentAuditLog` và ghi log mỗi lần gọi công cụ
- [ ] T083 Thêm công cụ `get_orders`, `get_student_progress`, `find_inactive_students`
- [ ] T084 Cấp 2: soạn nháp email, trả lời CSKH, đề xuất mã giảm giá (Admin duyệt)
- [ ] T085 Cấp 3: hành động có nút Xác nhận (tạo mã giảm giá, đóng/mở khóa học, gán hội thoại)

## Giai đoạn 10. Triển khai thật

- [ ] T090 Đổi mật khẩu tài khoản mẫu hoặc xóa chúng
- [ ] T091 Đổi toàn bộ API key và secret dùng thử
- [ ] T092 Kiểm tra HTTPS và cookie bảo mật
- [ ] T093 Chuyển cấu hình Azure OpenAI sang biến môi trường hoặc Key Vault
- [ ] T094 Sao lưu database
- [ ] T095 Thiết lập CI/CD trên GitHub Actions

## Giai đoạn 11. Luật trả lời cho AI (US11)

- [x] T100 Đọc `SupportController`, xác định chỗ dựng prompt và gọi Azure OpenAI
- [x] T101 Thêm entity `LuatAI`, `LuatAILichSu` vào `Models/` và `DbSet` trong `AppDbContext`
- [x] T102 Tạo migration `AddLuatAI`, chạy thử trên database phát triển
- [x] T103 Seed bộ luật mẫu trong `Program.cs` khi bảng trống
- [x] T104 `ILuatAIService` + `LuatAIService`: CRUD, ghi lịch sử mỗi lần sửa, dựng đoạn luật cho prompt (sắp theo ưu tiên, giới hạn độ dài)
- [x] T105 Khai báo luật an toàn cố định trong code (hằng số / lớp riêng), đứng đầu prompt
- [x] T106 Sửa `SupportController` (hoặc tách `ISupportAiService`) để ghép luật an toàn + luật Admin + `KienThucAI` vào system prompt
- [x] T107 `LuatAIController` (Admin, `[Authorize(Roles="Admin")]`, `[ValidateAntiForgeryToken]`): danh sách, tạo, sửa, bật/tắt, đổi thứ tự
- [x] T108 View quản lý luật + xem trước prompt; thêm liên kết từ trang `ChamSocKhachHang/Index.cshtml`
- [x] T109 Trang lịch sử sửa luật và nút khôi phục bản cũ
- [x] T110 Kiểm thử build và rà soát luồng bật/tắt, prompt safety, prompt injection; checklist thủ công ghi trong `implement_1.md`
- [x] T111 Kiểm tra quyền bằng `[Authorize(Roles="Admin")]` và anti-forgery trên các POST
- [x] T112 Cập nhật `lsdoi.md` và `implement.md`
## Phụ thuộc chính

Giai đoạn 1 → 2 → 3 → 4 → 5 → 6; giai đoạn 7 và 10 chạy sau khi các chức năng ổn định; T080 → T081 → T082 → T083 → T084 → T085.

Phụ thuộc: T100 → T101 → T102 → T103; T104, T105 → T106; T104 → T107 → T108 → T109; T106, T108 → T110, T111 → T112.

## Giai đoạn 13. Chứng nhận hoàn thành (US13)

- [x] T140 Chốt các câu hỏi mở: nguồn tên in trên chứng nhận, dạng mã, chữ ký, email thông báo
- [x] T141 Entity `ChungChi` + enum trạng thái + `DbSet` trong `AppDbContext`
- [x] T142 Migration `AddChungChi` (unique `UserId`+`KhoaHocId`, unique `MaChungChi`)
- [x] T143 `IChungChiService` + `ChungChiService`: cấp (idempotent), sinh mã, lấy, xác thực, thu hồi
- [x] T144 Gắn vào `HocTapController`: sau khi hoàn thành bài, nếu đủ 100% thì cấp chứng nhận
- [x] T145 `Controllers/ChungChiController.cs`: `Index/{khoaHocId}` (chỉ chủ sở hữu) và `XacThuc/{ma}` (công khai)
- [x] T146 Chép mẫu `ChungChi.cshtml` vào `Views/ChungChi/Index.cshtml`, nối `ChungChiViewModel`; thêm view `XacThuc.cshtml`
- [x] T147 Cấp bổ sung chứng nhận cho học viên đã hoàn thành 100% trước khi có chức năng (script hoặc nút Admin chạy một lần)
- [x] T148 Nút "Xem chứng nhận" trên trang khóa học đã mua khi đạt 100%
- [x] T149 `Areas/Admin/Controllers/ChungChiController.cs` + view: danh sách, tìm, thu hồi kèm lý do
- [x] T150 [P] Email thông báo kèm đường dẫn chứng nhận (nếu chọn ở T140)
- [x] T151 Kiểm thử: hoàn thành bài cuối thì có chứng nhận; hoàn thành lặp không tạo bản mới; chưa đủ 100% không có chứng nhận
- [x] T152 Kiểm thử quyền: người khác không xem được chứng nhận của mình; trang xác thực chỉ hiện thông tin tối thiểu; mã sai báo không tìm thấy; chứng nhận thu hồi báo không còn hiệu lực
- [x] T153 Kiểm thử in: chứng nhận in đúng A4 ngang, chữ tiếng Việt có dấu, tên dài vẫn vừa khung
- [x] T154 Nối với US12: sự kiện cấp chứng nhận tạo bản nháp bài fanpage (nếu học viên đồng ý)
- [x] T155 Cập nhật `lsdoi.md` và `yeucau/implement.md`

Phụ thuộc: T140 → T141 → T142 → T143 → T144 → T145 → T146 → T148; T143 → T147; T143 → T149; T144 → T151; T145, T149 → T152; T146 → T153; T144 → T154 (sau khi có T129); T151, T152, T153 → T155.

## Giai đoạn 14. Cải thiện quản lý bài học và khóa học

- [x] T160 Thêm upload video bài học, hỗ trợ MP4/WebM/OGG và giới hạn 500 MB
- [x] T161 Lưu video mới ngoài `wwwroot` tại `App_Data/khoahoc/videos`
- [x] T162 Thêm endpoint phát video có kiểm tra quyền sở hữu, học thử và Admin
- [x] T163 Thêm kiểm tra chữ ký file video và lưu video theo streaming
- [x] T164 Cho Admin đổi thứ tự bài học bằng nút đưa lên/xuống
- [x] T165 Kiểm tra slug khóa học trùng khi thêm và sửa
- [x] T166 Hiển thị cảnh báo khóa học chưa có chương hoặc bài học
- [x] T167 Ngăn xóa khóa học đã có đơn hàng hoặc học viên đăng ký
- [ ] T168 Di chuyển các video cũ từ `wwwroot/uploads/khoahoc/videos` sang vùng bảo vệ
- [ ] T169 Bổ sung kiểm thử tự động cho endpoint phát video và action đổi thứ tự

Phụ thuộc: T160 → T161 → T162 → T163; T042 → T164, T165, T166, T167; T161 → T168; T162 → T169.
