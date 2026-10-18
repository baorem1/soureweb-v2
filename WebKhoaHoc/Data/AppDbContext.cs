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
        public DbSet<BaiHoc> BaiHocs { get; set; }
        public DbSet<CauHinhKenh> CauHinhKenhs { get; set; }
        public DbSet<ChuongHoc> ChuongHocs { get; set; }
        public DbSet<DangKyKhoaHoc> DangKyKhoaHocs { get; set; }
        public DbSet<DanhGia> DanhGias { get; set; }
        public DbSet<DanhMuc> DanhMucs { get; set; }
        public DbSet<DonHang> DonHangs { get; set; }
        public DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; } // THÊM DÒNG NÀY
        public DbSet<GiangVien> GiangViens { get; set; }
        public DbSet<GioHangChiTiet> GioHangChiTiets { get; set; }
        public DbSet<HoiThoai> HoiThoais { get; set; }
        public DbSet<KhoaHoc> KhoaHocs { get; set; }
        public DbSet<KienThucAI> KienThucAIs { get; set; }
        public DbSet<MaGiamGia> MaGiamGias { get; set; }
        public DbSet<TaiLieu> TaiLieus { get; set; }
        public DbSet<TienDoHoc> TienDoHocs { get; set; }
        public DbSet<TinNhan> TinNhans { get; set; }
    }
}