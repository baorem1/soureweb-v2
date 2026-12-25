using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // Khai báo toàn bộ các bảng (DbSet)
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<BaoLoi> BaoLois { get; set; }
        public DbSet<BaiHoc> BaiHocs { get; set; }
        public DbSet<CauHinhKenh> CauHinhKenhs { get; set; }
        public DbSet<ChungChi> ChungChis { get; set; }
        public DbSet<ChuongHoc> ChuongHocs { get; set; }
        public DbSet<DangKyKhoaHoc> DangKyKhoaHocs { get; set; }
        public DbSet<DanhGia> DanhGias { get; set; }
        public DbSet<BinhLuan> BinhLuans { get; set; }
        public DbSet<DanhMuc> DanhMucs { get; set; }
        public DbSet<DonHang> DonHangs { get; set; }
        public DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }
        public DbSet<FacebookPagePost> FacebookPagePosts { get; set; }
        public DbSet<GiangVien> GiangViens { get; set; }
        public DbSet<GioHangChiTiet> GioHangChiTiets { get; set; }
        public DbSet<HoiThoai> HoiThoais { get; set; }
        public DbSet<KhoaHoc> KhoaHocs { get; set; }
        public DbSet<KienThucAI> KienThucAIs { get; set; }
        public DbSet<LuatAI> LuatAIs { get; set; }
        public DbSet<LuatAILichSu> LuatAILichSus { get; set; }
        public DbSet<MaGiamGia> MaGiamGias { get; set; }
        public DbSet<TaiLieu> TaiLieus { get; set; }
        public DbSet<TienDoHoc> TienDoHocs { get; set; }
        public DbSet<TinNhan> TinNhans { get; set; }
        public DbSet<ThongBao> ThongBaos { get; set; }
        public DbSet<ThongBaoTepDinhKem> ThongBaoTepDinhKems { get; set; }
        public DbSet<YouTubeChannelConnection> YouTubeChannelConnections { get; set; }
        public DbSet<YouTubeAutoReplyLog> YouTubeAutoReplyLogs { get; set; }
        public DbSet<WebAuditLog> WebAuditLogs { get; set; }

        // =========================================================
        // CẤU HÌNH PRECISION CHO CÁC TRƯỜNG DECIMAL
        // =========================================================
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<YouTubeChannelConnection>()
                .Property(connection => connection.Id)
                .ValueGeneratedNever();

            builder.Entity<YouTubeAutoReplyLog>()
                .HasIndex(log => log.CommentId)
                .IsUnique();

            builder.Entity<YouTubeAutoReplyLog>()
                .HasIndex(log => log.AttemptedAtUtc);

            builder.Entity<WebAuditLog>()
                .HasIndex(log => log.OccurredAtUtc);

            builder.Entity<WebAuditLog>()
                .HasIndex(log => new { log.ActorUserId, log.OccurredAtUtc });

            // Cấu hình cho bảng KhoaHoc
            builder.Entity<KhoaHoc>()
                .Property(k => k.GiaGoc)
                .HasPrecision(18, 0); // 18 chữ số, 0 số thập phân

            builder.Entity<KhoaHoc>()
                .Property(k => k.GiaKhuyenMai)
                .HasPrecision(18, 0);

            builder.Entity<KhoaHoc>()
                .HasOne(course => course.GiangVien)
                .WithMany(instructor => instructor.KhoaHocs)
                .HasForeignKey(course => course.GiangVienId)
                .OnDelete(DeleteBehavior.Restrict);

            // Cấu hình cho bảng DonHang
            builder.Entity<DonHang>()
                .Property(d => d.TongTien)
                .HasPrecision(18, 0);

            builder.Entity<DonHang>()
                .Property(d => d.SoTienGiam)
                .HasPrecision(18, 0);

            builder.Entity<DonHang>()
                .Property(d => d.ThanhTien)
                .HasPrecision(18, 0);

            // Cấu hình cho bảng ChiTietDonHang
            builder.Entity<ChiTietDonHang>()
                .Property(c => c.DonGia)
                .HasPrecision(18, 0);

            // Mỗi học viên chỉ có một đăng ký và một tiến độ cho mỗi bài học.
            builder.Entity<DangKyKhoaHoc>()
                .HasIndex(d => new { d.UserId, d.KhoaHocId })
                .IsUnique();

            builder.Entity<TienDoHoc>()
                .HasIndex(t => new { t.UserId, t.BaiHocId })
                .IsUnique();

            builder.Entity<ChungChi>()
                .HasIndex(c => new { c.UserId, c.KhoaHocId })
                .IsUnique();

            builder.Entity<ChungChi>()
                .HasIndex(c => c.MaChungChi)
                .IsUnique();

            builder.Entity<FacebookPagePost>()
                .HasIndex(post => post.EventKey)
                .IsUnique();

            builder.Entity<FacebookPagePost>()
                .HasIndex(post => new { post.StudentUserId, post.Status });

            builder.Entity<ThongBao>()
                .HasIndex(notification => new { notification.UserId, notification.MaSuKien })
                .IsUnique();

            builder.Entity<ThongBao>()
                .HasOne(notification => notification.User)
                .WithMany(user => user.ThongBaos)
                .HasForeignKey(notification => notification.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ThongBaoTepDinhKem>()
                .HasOne(attachment => attachment.ThongBao)
                .WithMany(notification => notification.TepDinhKems)
                .HasForeignKey(attachment => attachment.ThongBaoId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<DangKyKhoaHoc>()
                .Property(enrollment => enrollment.LastActivityAt)
                .HasDefaultValueSql("GETDATE()");

            builder.Entity<HoiThoai>()
                .HasOne(hoiThoai => hoiThoai.User)
                .WithMany(user => user.HoiThoais)
                .HasForeignKey(hoiThoai => hoiThoai.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TinNhan>()
                .HasOne<TinNhan>()
                .WithMany()
                .HasForeignKey(message => message.TraLoiChoTinNhanId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}