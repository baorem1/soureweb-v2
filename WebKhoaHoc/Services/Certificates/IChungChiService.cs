using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public interface IChungChiService
    {
        /// <summary>
        /// Cấp chứng nhận hoàn thành khóa học (đảm bảo tính idempotent, không tạo trùng).
        /// </summary>
        Task<ChungChi?> CapChungChiAsync(string userId, int khoaHocId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy chứng chỉ của một học viên cho một khóa học.
        /// </summary>
        Task<ChungChi?> LayChungChiCuaHocVienAsync(string userId, int khoaHocId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Tra cứu xác thực chứng nhận công khai theo mã.
        /// </summary>
        Task<ChungChi?> XacThucChungChiAsync(string maChungChi, CancellationToken cancellationToken = default);

        /// <summary>
        /// Thu hồi chứng nhận kèm lý do.
        /// </summary>
        Task<bool> ThuHoiChungChiAsync(int chungChiId, string lyDo, CancellationToken cancellationToken = default);

        /// <summary>
        /// Khôi phục hiệu lực chứng nhận.
        /// </summary>
        Task<bool> KhoiPhucChungChiAsync(int chungChiId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lấy danh sách chứng nhận cho Admin có lọc và phân trang.
        /// </summary>
        Task<(List<ChungChi> Items, int TotalCount)> LayDanhSachAdminAsync(string? search, TrangThaiChungChi? trangThai, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);

        /// <summary>
        /// Quét và cấp bổ sung chứng nhận cho các học viên đã hoàn thành 100% nhưng chưa có chứng chỉ.
        /// </summary>
        Task<int> CapBoSungChungChiAsync(CancellationToken cancellationToken = default);
    }
}

