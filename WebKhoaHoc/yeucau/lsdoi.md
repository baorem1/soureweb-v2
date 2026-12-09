# Lịch sử thay đổi

## 2026-10-27

### 1. Kiểm thử và bảo vệ luồng học tuần tự

- Bài học được sắp xếp theo thứ tự chương và thứ tự bài.
- Người học chỉ được mở bài đầu tiên hoặc bài tiếp theo sau khi hoàn thành bài trước.
- Không thể đánh dấu hoàn thành bài phía sau bằng cách gửi request trực tiếp.
- Sau khi hoàn thành bài, hệ thống tự chuyển sang bài kế tiếp.
- Thêm kiểm tra chống truy cập bài học không thuộc khóa học.
- Thêm `[ValidateAntiForgeryToken]` cho action đánh dấu hoàn thành.

### 2. Ràng buộc dữ liệu tiến độ

- Thêm unique index cho cặp `UserId` và `KhoaHocId` trong `DangKyKhoaHoc`.
- Thêm unique index cho cặp `UserId` và `BaiHocId` trong `TienDoHoc`.
- Tạo migration: `AddLearningProgressUniqueIndexes`.

### Kết quả kiểm tra

- Build project: thành công.
- EF Core migration: tạo thành công.
- Chưa có test project tự động trong solution; các trường hợp bên dưới cần kiểm tra thủ công trên tài khoản mẫu:
  - Đăng nhập bằng `student@edutech.com` / `Student@123`.
  - Mở bài 1 và thử truy cập bài 2 trước khi hoàn thành bài 1.
  - Hoàn thành bài 1 và kiểm tra tự động chuyển sang bài 2.
  - Tải lại trang và kiểm tra tiến độ vẫn được lưu.
  - Thử gửi request hoàn thành bài 3 khi bài 2 chưa hoàn thành.
  - Hoàn thành toàn bộ khóa học và kiểm tra tiến độ đạt 100%.

## 2026-11-05

### Luật trả lời AI cho CSKH (T100-T112)

- Thêm `LuatAI` và `LuatAILichSu`, migration `AddLuatAI`, cùng dữ liệu luật mẫu.
- Thêm `ILuatAIService`/`LuatAIService` hỗ trợ CRUD, bật/tắt, ưu tiên, xem lịch sử và khôi phục.
- Thêm luật an toàn cố định chống prompt injection và giới hạn phạm vi trả lời.
- Tích hợp luật an toàn, luật Admin và `KienThucAI` vào phản hồi AI của `SupportController`.
- Thêm Admin UI `/Admin/LuatAI` để quản lý luật, xem trước prompt, xem lịch sử và khôi phục phiên bản.
- Từ trang CSKH Admin có liên kết tới trang quản lý luật.
- Xác thực role Admin và anti-forgery cho các thao tác thay đổi luật.
- Build project thành công; kiểm thử Azure OpenAI thực tế cần thực hiện khi có Endpoint, ApiKey và Deployment.

## 2026-11-24

### Chứng nhận hoàn thành khóa học (US13, T140-T155)

- Thêm entity `ChungChi`, enum `TrangThaiChungChi`, migration `AddChungChi` với hai unique index: (`UserId`, `KhoaHocId`) và `MaChungChi`.
- Thêm `IChungChiService` và `ChungChiService`: Cấp chứng nhận tự động (idempotent), kiểm tra 100% tiến độ ở máy chủ, sinh mã ngẫu nhiên duy nhất `WKH-YYYY-XXXXXX`, lưu bản sao tên học viên và khóa học tại thời điểm cấp.
- Tự động cấp chứng nhận trong `HocTapController.HoanThanhBaiHoc` khi học viên hoàn thành bài cuối cùng (100% tiến độ), gửi email thông báo (T150) và nối sự kiện với tạo bài tốt nghiệp Fanpage (T154).
- Thêm `ChungChiController`:
  - `Index/{khoaHocId}`: Xem và in mẫu chứng nhận A4 ngang theo thiết kế, bảo vệ quyền riêng tư chỉ cho phép học viên sở hữu (hoặc Admin).
  - `XacThuc`: Trang tra cứu công khai theo mã chứng chỉ, chỉ hiển thị thông tin tối thiểu (tên học viên, tên khóa học, ngày cấp, trạng thái), bảo vệ thông tin cá nhân.
- Giao diện học viên: Bổ sung nút "Xem chứng nhận" trên trang Khóa học của tôi (`KhoaHocCuaToi.cshtml`) khi đạt 100%, bổ sung link tra cứu chứng nhận vào header và footer.
- Khu vực Admin (`/Admin/ChungChi`):
  - Danh sách chứng nhận kèm tìm kiếm, lọc theo trạng thái, phân trang.
  - Thu hồi chứng nhận kèm lý do và khôi phục hiệu lực.
  - Chức năng cấp bổ sung chứng nhận một chạm cho toàn bộ học viên đã đạt 100% từ trước (T147).
  - Tích hợp mục "QL Chứng Nhận" vào thanh điều hướng Admin.
- Build project thành công (0 error), kiểm tra bảo mật phân quyền và anti-forgery đầy đủ.

## Cập nhật quản lý bài học và khóa học

- Bổ sung upload video bài học với các định dạng MP4, WebM, OGG và giới hạn 500 MB.
- Video mới được lưu ngoài `wwwroot` tại `App_Data/khoahoc/videos`; việc phát video đi qua endpoint kiểm tra quyền.
- Bổ sung kiểm tra chữ ký file và lưu video theo streaming.
- Học viên đã mua khóa học, bài học thử hợp lệ và Admin được cấp quyền phát video.
- Thêm chức năng đưa bài học lên/xuống trong cùng chương.
- Thêm kiểm tra slug khóa học trùng.
- Trang quản trị hiển thị số chương, số bài và cảnh báo khóa học thiếu nội dung.
- Ngăn xóa khóa học đã có đơn hàng hoặc học viên đăng ký để bảo toàn lịch sử dữ liệu.
- Build project thành công sau khi cập nhật.
