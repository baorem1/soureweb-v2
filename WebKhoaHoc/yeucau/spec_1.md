# Specification: WebKhoaHoc

> Mô tả **cái gì** và **vì sao**, không nói công nghệ cụ thể (phần đó ở `plan.md`). Dựng lại từ file tổng hợp dự án; mục nào chưa chắc đánh dấu **[CẦN XÁC NHẬN]**.

## 1. Bối cảnh và vấn đề

Đơn vị đào tạo cần kênh riêng để bán khóa học và cho học viên học trực tuyến, thay vì phụ thuộc nền tảng bên thứ ba. Khách hàng nhắn hỏi ở nhiều kênh và mọi thời điểm, tốn nhân lực chăm sóc. Admin cần nhìn nhanh doanh thu, đơn hàng, tiến độ học viên mà không phải lục từng màn hình.

## 2. Mục tiêu

- Bán khóa học với luồng giỏ hàng và thanh toán đầy đủ.
- Học viên học theo lộ trình tuần tự, có tiến độ rõ ràng.
- Admin quản lý toàn bộ nội dung, đơn hàng, học viên, doanh thu, hội thoại.
- AI phản hồi tin nhắn khách hàng ở web, page Facebook, TikTok.
- AI hỗ trợ Admin hỏi đáp số liệu và (sau này) hỗ trợ quản lý.

**Ngoài phạm vi hiện tại:** quiz sau chương, chứng chỉ, xuất báo cáo Excel/PDF, AI tự thực hiện hành động.

## 3. Tác nhân

| Tác nhân | Mô tả |
| --- | --- |
| Khách | Chưa đăng nhập, xem và tìm khóa học |
| Học viên | Đã đăng nhập, mua và học khóa học |
| Admin | Quản trị toàn hệ thống |
| Trợ lý AI | Phản hồi khách; trả lời báo cáo cho Admin |

## 4. User stories và tiêu chí chấp nhận

### US1. Tìm và xem khóa học (Khách)
Là khách, tôi tìm kiếm và lọc khóa học để chọn được khóa phù hợp.
- Tìm theo từ khóa; lọc theo danh mục, cấp độ, đánh giá.
- Trang chi tiết hiển thị nội dung, giảng viên, đánh giá.

### US2. Tài khoản (Khách/Học viên)
- Đăng ký, đăng nhập bằng email hoặc Google.
- Quản lý hồ sơ cá nhân.

### US3. Mua và thanh toán (Học viên)
- Thêm khóa học vào giỏ, thanh toán bằng **MoMo** hoặc **chuyển khoản ngân hàng**.
- Có thể áp mã giảm giá.
- Thanh toán hợp lệ thì khóa học xuất hiện trong mục "khóa học đã mua".

### US4. Học tuần tự (Học viên)
- Khóa học chia chương và bài; sắp theo thứ tự chương rồi thứ tự bài.
- Bài đầu tiên có thể cấu hình học thử.
- Hoàn thành bài trước mới mở bài sau; request trực tiếp để hoàn thành bài phía sau bị từ chối.
- Hoàn thành bài thì chuyển sang bài kế tiếp; hiển thị phần trăm tiến độ khóa học, lưu theo tài khoản.

### US5. Đánh giá khóa học (Học viên)
- Học viên gửi đánh giá; điểm hiển thị ở trang khóa học và dùng cho bộ lọc. **[CẦN XÁC NHẬN: chỉ người đã mua mới được đánh giá?]**

### US6. Hỗ trợ khách hàng bằng AI (Khách/Học viên)
- Nhắn tin trên website, AI trả lời dựa trên kho kiến thức.
- Hội thoại được lưu; khi cần, chuyển nhân viên xử lý.
- Kênh page Facebook và TikTok. **[CẦN XÁC NHẬN: mức độ đã làm]**

### US7. Quản trị nội dung (Admin)
- CRUD danh mục, khóa học, chương, bài học, giảng viên, mã giảm giá.
- Quản lý học viên, hóa đơn, doanh thu.

### US8. Dashboard và báo cáo (Admin)
- Dashboard hiển thị doanh thu, đơn hàng, học viên, đánh giá.
- Trợ lý AI trả lời: khóa học bán chạy nhất, doanh thu 7 ngày qua, số đơn hàng, số hội thoại cần xử lý.
- Trợ lý chỉ đọc, không đổi dữ liệu.

### US9. Theo dõi tiến độ học viên (Admin)
Trang `/Admin/HocVien/TienDo/{khoaHocId}` hiển thị: tổng học viên, tổng bài học, số học viên hoàn thành, tiến độ trung bình, biểu đồ phần trăm từng học viên, số bài hoàn thành, bài gần nhất và thời gian hoàn thành.

### US10. Quản lý hội thoại CSKH (Admin)
- Xem danh sách hội thoại, xác định hội thoại cần nhân viên, trả lời hoặc xử lý.
### US11. viết luật trả lời cho AI (Admin) khi cskh
- Admin tạo, sửa, bật/tắt, sắp thứ tự ưu tiên các luật trả lời trong trang quản trị.
- Luật gồm: giọng điệu, phạm vi được trả lời, điều không được nói, khi nào chuyển nhân viên.
- Luật luôn được áp dụng cho mọi hội thoại mới trên mọi kênh (web, Facebook, TikTok).
- Có luật an toàn cố định trong code, Admin không tắt được.
- Có thể xem lịch sử ai sửa luật và khi nào.
## 5. Yêu cầu phi chức năng

- Secret không nằm trong Git; Admin tách quyền bằng vai trò.
- Không có dữ liệu trùng đăng ký hoặc tiến độ.
- Chưa cấu hình AI thì site vẫn chạy.
- Có log cho lỗi thanh toán và lỗi Agent.

## 6. Thực thể dữ liệu chính

`ApplicationUser`, `KhoaHoc`, `ChuongHoc`, `BaiHoc`, `DangKyKhoaHoc`, `TienDoHoc`, `DonHang`, `ChiTietDonHang`, `DanhGia`, `HoiThoai`, `TinNhan`, `KienThucAI` (cùng danh mục, giảng viên, mã giảm giá).

## 7. Câu hỏi còn mở

1. Facebook và TikTok đã tới mức nào (nhận webhook, gửi lại tin)?
2. AI quyết định khi nào chuyển hội thoại cho nhân viên?
3. Mã giảm giá áp theo khóa học, theo đơn hay theo thời gian?
4. Có hoàn tiền / thu hồi quyền học khi hủy đơn không?
1. 
### US13. Chứng nhận hoàn thành khóa học
- Khi học viên hoàn thành 100% bài học của khóa, hệ thống **tự động cấp** chứng nhận.
- Chứng nhận có: tên học viên, tên khóa học, ngày hoàn thành, mã chứng nhận duy nhất, theo mẫu A4 ngang đã thiết kế.
- Học viên xem chứng nhận trong mục khóa học đã mua, in hoặc lưu PDF.
- Mỗi học viên chỉ có một chứng nhận cho mỗi khóa học; hoàn thành lại không tạo bản mới.
- Chứng nhận đã cấp **giữ nguyên** nội dung dù sau đó đổi tên khóa học hoặc đổi tên tài khoản.
- Ai có mã chứng nhận có thể vào trang xác thực công khai để biết chứng nhận có thật không; trang chỉ hiển thị tên học viên, tên khóa học, ngày hoàn thành và trạng thái, không hiển thị email hay thông tin liên hệ.
- Admin xem danh sách chứng nhận đã cấp và có thể **thu hồi** (kèm lý do); chứng nhận bị thu hồi hiển thị "không còn hiệu lực" ở trang xác thực.
- Học viên chưa hoàn thành khóa, hoặc chưa mua khóa, không xem được chứng nhận của khóa đó.

## 8. Cập nhật yêu cầu quản lý nội dung và video

### US14. Quản lý bài học

- Admin có thể thêm bài học bằng link YouTube hoặc tải video lên.
- Video upload chỉ hỗ trợ MP4, WebM và OGG, có giới hạn dung lượng.
- Video khóa học trả phí được lưu ngoài `wwwroot` và chỉ được phát qua endpoint kiểm tra quyền.
- Học viên đã mua khóa học được xem video; bài học thử đầu tiên được xem theo cấu hình.
- Admin có thể thay video, xem video và hệ thống xóa video local cũ khi thay thế.
- Admin có thể đưa bài học lên trước hoặc xuống sau trong cùng một chương.

### US15. Quản lý tính toàn vẹn khóa học

- Slug khóa học không được trùng.
- Danh sách Admin cảnh báo khóa học chưa có chương hoặc bài học.
- Không được xóa khóa học đã phát sinh đơn hàng hoặc học viên đăng ký; Admin phải ẩn khóa học thay thế.
