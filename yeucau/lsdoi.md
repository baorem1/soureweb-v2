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
