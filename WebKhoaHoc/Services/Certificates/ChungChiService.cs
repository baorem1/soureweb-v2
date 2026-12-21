using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public class ChungChiService : IChungChiService
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IFacebookPagePostService _facebookPagePostService;
        private readonly ILogger<ChungChiService> _logger;

        private const string CodeChars = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

        public ChungChiService(
            AppDbContext context,
            IEmailService emailService,
            IFacebookPagePostService facebookPagePostService,
            ILogger<ChungChiService> logger)
        {
            _context = context;
            _emailService = emailService;
            _facebookPagePostService = facebookPagePostService;
            _logger = logger;
        }

        public async Task<ChungChi?> CapChungChiAsync(string userId, int khoaHocId, CancellationToken cancellationToken = default)
        {
            // 1. Kiểm tra chứng nhận đã tồn tại chưa (đảm bảo idempotent)
            var existing = await _context.ChungChis
                .FirstOrDefaultAsync(c => c.UserId == userId && c.KhoaHocId == khoaHocId, cancellationToken);

            if (existing != null)
            {
                return existing;
            }

            // 2. Kiểm tra thông tin người dùng và khóa học
            var user = await _context.ApplicationUsers
                .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
            if (user == null) return null;

            var khoaHoc = await _context.KhoaHocs
                .Include(k => k.ChuongHocs)
                    .ThenInclude(c => c.BaiHocs)
                .FirstOrDefaultAsync(k => k.Id == khoaHocId, cancellationToken);
            if (khoaHoc == null) return null;

            var dangKy = await _context.DangKyKhoaHocs
                .FirstOrDefaultAsync(d => d.UserId == userId && d.KhoaHocId == khoaHocId, cancellationToken);
            if (dangKy == null) return null;

            // 3. Kiểm tra điều kiện hoàn thành 100% bài học ở máy chủ
            var allBaiHocIds = khoaHoc.ChuongHocs
                .OrderBy(c => c.ThuTu)
                .SelectMany(c => c.BaiHocs.OrderBy(b => b.ThuTu))
                .Select(b => b.Id)
                .ToList();

            if (allBaiHocIds.Count == 0) return null;

            var completedCount = await _context.TienDoHocs
                .Where(t => t.UserId == userId && t.DaHoanThanh && allBaiHocIds.Contains(t.BaiHocId))
                .Select(t => t.BaiHocId)
                .Distinct()
                .CountAsync(cancellationToken);

            if (completedCount < allBaiHocIds.Count)
            {
                // Chưa hoàn thành đủ 100%
                return null;
            }

            // Lấy thời điểm hoàn thành bài học gần nhất
            var latestCompletion = await _context.TienDoHocs
                .Where(t => t.UserId == userId && t.DaHoanThanh && allBaiHocIds.Contains(t.BaiHocId))
                .OrderByDescending(t => t.NgayHoanThanh)
                .Select(t => (DateTime?)t.NgayHoanThanh)
                .FirstOrDefaultAsync(cancellationToken);

            DateTime ngayHoanThanh = latestCompletion ?? DateTime.Now;

            // 4. Sinh mã chứng nhận duy nhất
            string maChungChi = await SinhMaChungChiDuyNhatAsync(cancellationToken);

            // 5. Đóng băng bản sao tên học viên và tên khóa học
            string tenIn = !string.IsNullOrWhiteSpace(user.HoTen) ? user.HoTen.Trim() : (user.UserName ?? "Học viên");

            var chungChi = new ChungChi
            {
                MaChungChi = maChungChi,
                UserId = userId,
                KhoaHocId = khoaHocId,
                TenHocVien = tenIn,
                TenKhoaHoc = khoaHoc.TenKhoaHoc.Trim(),
                NgayHoanThanh = ngayHoanThanh,
                NgayCap = DateTime.Now,
                TrangThai = TrangThaiChungChi.HieuLuc
            };

            _context.ChungChis.Add(chungChi);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                // Trường hợp chạy song song đã có bản ghi khác vừa thêm
                _logger.LogWarning(ex, "Trùng lặp khi lưu chứng nhận cho UserId {UserId}, KhoaHocId {KhoaHocId}", userId, khoaHocId);
                var reloaded = await _context.ChungChis
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.KhoaHocId == khoaHocId, cancellationToken);
                if (reloaded != null) return reloaded;
                throw;
            }

            // 6. Gửi email thông báo (T150)
            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var subject = $"[spaceX-VN] Chúc mừng bạn đã hoàn thành khóa học {khoaHoc.TenKhoaHoc}";
                        var body = $@"
                            <div style=""font-family: Arial, sans-serif; line-height: 1.6; color: #333;"">
                                <h2 style=""color: #1d4ed8;"">Chúc mừng {chungChi.TenHocVien}!</h2>
                                <p>Bạn đã hoàn thành xuất sắc toàn bộ chương trình khóa học <strong>{khoaHoc.TenKhoaHoc}</strong> tại nền tảng đào tạo <strong>spaceX-VN</strong>.</p>
                                <p>Mã chứng nhận của bạn: <strong style=""color: #b45309; font-size: 16px;"">{chungChi.MaChungChi}</strong></p>
                                <p>Ngày hoàn thành: <strong>{chungChi.NgayHoanThanh:dd/MM/yyyy}</strong></p>
                                <hr style=""border: none; border-top: 1px solid #e5e7eb; margin: 20px 0;"" />
                                <p>Bạn có thể xem và in chứng nhận trực tuyến bất cứ lúc nào trong mục <em>Khóa học của tôi</em> hoặc truy cập đường dẫn sau:</p>
                                <p><a href=""/ChungChi/Index?khoaHocId={khoaHocId}"" style=""background: #1d4ed8; color: #ffffff; padding: 10px 18px; text-decoration: none; border-radius: 6px; display: inline-block;"">Xem chứng nhận của bạn</a></p>
                                <p style=""margin-top: 25px; font-size: 13px; color: #6b7280;"">Bất kỳ ai cũng có thể xác minh chứng chỉ này tại trang tra cứu công khai: <a href=""/ChungChi/XacThuc?ma={chungChi.MaChungChi}"">Tra cứu chứng nhận {chungChi.MaChungChi}</a></p>
                            </div>";
                        await _emailService.SendEmailAsync(user.Email, subject, body);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Không thể gửi email chúc mừng cấp chứng chỉ tới {Email}", user.Email);
                    }
                });
            }

            // 7. Nối với US12: Kích hoạt tạo bài fanpage tốt nghiệp nếu học viên đồng ý (T154)
            try
            {
                await _facebookPagePostService.QueueGraduationPostAsync(khoaHoc, user.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Lỗi khi kích hoạt tạo bài Facebook tốt nghiệp cho UserId {UserId}", userId);
            }

            return chungChi;
        }

        public async Task<ChungChi?> LayChungChiCuaHocVienAsync(string userId, int khoaHocId, CancellationToken cancellationToken = default)
        {
            return await _context.ChungChis
                .Include(c => c.KhoaHoc)
                .FirstOrDefaultAsync(c => c.UserId == userId && c.KhoaHocId == khoaHocId, cancellationToken);
        }

        public async Task<ChungChi?> XacThucChungChiAsync(string maChungChi, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(maChungChi)) return null;

            var cleanCode = maChungChi.Trim();
            return await _context.ChungChis
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.MaChungChi.ToUpper() == cleanCode.ToUpper(), cancellationToken);
        }

        public async Task<bool> ThuHoiChungChiAsync(int chungChiId, string lyDo, CancellationToken cancellationToken = default)
        {
            var chungChi = await _context.ChungChis.FindAsync(new object[] { chungChiId }, cancellationToken);
            if (chungChi == null) return false;

            chungChi.TrangThai = TrangThaiChungChi.ThuHoi;
            chungChi.LyDoThuHoi = string.IsNullOrWhiteSpace(lyDo) ? "Bị thu hồi bởi quản trị viên" : lyDo.Trim();
            chungChi.NgayThuHoi = DateTime.Now;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> KhoiPhucChungChiAsync(int chungChiId, CancellationToken cancellationToken = default)
        {
            var chungChi = await _context.ChungChis.FindAsync(new object[] { chungChiId }, cancellationToken);
            if (chungChi == null) return false;

            chungChi.TrangThai = TrangThaiChungChi.HieuLuc;
            chungChi.LyDoThuHoi = null;
            chungChi.NgayThuHoi = null;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<(List<ChungChi> Items, int TotalCount)> LayDanhSachAdminAsync(
            string? search,
            TrangThaiChungChi? trangThai,
            int page = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var query = _context.ChungChis
                .Include(c => c.KhoaHoc)
                .Include(c => c.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c =>
                    c.MaChungChi.Contains(s) ||
                    c.TenHocVien.Contains(s) ||
                    c.TenKhoaHoc.Contains(s) ||
                    (c.User != null && c.User.Email != null && c.User.Email.Contains(s)));
            }

            if (trangThai.HasValue)
            {
                query = query.Where(c => c.TrangThai == trangThai.Value);
            }

            int totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(c => c.NgayCap)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }

        public async Task<int> CapBoSungChungChiAsync(CancellationToken cancellationToken = default)
        {
            // Lấy danh sách toàn bộ đăng ký khóa học
            var dangKys = await _context.DangKyKhoaHocs
                .Include(d => d.KhoaHoc)
                    .ThenInclude(k => k.ChuongHocs)
                        .ThenInclude(c => c.BaiHocs)
                .ToListAsync(cancellationToken);

            int capMoi = 0;

            foreach (var dk in dangKys)
            {
                var allBai = dk.KhoaHoc?.ChuongHocs
                    .SelectMany(c => c.BaiHocs)
                    .Select(b => b.Id)
                    .ToList();

                if (allBai == null || allBai.Count == 0) continue;

                // Kiểm tra đã có chứng chỉ chưa
                bool daCo = await _context.ChungChis
                    .AnyAsync(c => c.UserId == dk.UserId && c.KhoaHocId == dk.KhoaHocId, cancellationToken);
                if (daCo) continue;

                // Kiểm tra số bài hoàn thành
                int soBaiDaHoc = await _context.TienDoHocs
                    .Where(t => t.UserId == dk.UserId && t.DaHoanThanh && allBai.Contains(t.BaiHocId))
                    .Select(t => t.BaiHocId)
                    .Distinct()
                    .CountAsync(cancellationToken);

                if (soBaiDaHoc >= allBai.Count)
                {
                    var res = await CapChungChiAsync(dk.UserId, dk.KhoaHocId, cancellationToken);
                    if (res != null) capMoi++;
                }
            }

            return capMoi;
        }

        private async Task<string> SinhMaChungChiDuyNhatAsync(CancellationToken cancellationToken)
        {
            int year = DateTime.Now.Year;
            for (int i = 0; i < 20; i++)
            {
                string randomPart = GenerateRandomString(6);
                string code = $"WKH-{year}-{randomPart}";

                bool exists = await _context.ChungChis
                    .AnyAsync(c => c.MaChungChi == code, cancellationToken);

                if (!exists)
                {
                    return code;
                }
            }

            // Fallback nếu trùng nhiều lần
            return $"WKH-{year}-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";
        }

        private static string GenerateRandomString(int length)
        {
            var chars = new char[length];
            var bytes = new byte[length];
            RandomNumberGenerator.Fill(bytes);

            for (int i = 0; i < length; i++)
            {
                chars[i] = CodeChars[bytes[i] % CodeChars.Length];
            }

            return new string(chars);
        }
    }
}

