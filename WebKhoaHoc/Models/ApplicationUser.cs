using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace WebKhoaHoc.Models
{
    /// <summary>Tài khoản người dùng (học viên / admin) - mở rộng từ ASP.NET Core Identity.</summary>
    public class ApplicationUser : IdentityUser
    {
        public const string DefaultAvatarUrl = "/images/default-avatar.svg";

        [Display(Name = "Họ tên")]
        [StringLength(100)]
        public string HoTen { get; set; }

        [Display(Name = "Ảnh đại diện")]
        [StringLength(300)]
        public string? AnhDaiDien { get; set; } = DefaultAvatarUrl;

        [Display(Name = "Đồng ý công khai tên và ảnh đại diện khi tốt nghiệp")]
        public bool DongYCongKhaiTotNghiep { get; set; }

        [Display(Name = "Ngày sinh")]
        public DateTime? NgaySinh { get; set; }

        [Display(Name = "Ngày tạo")]
        public DateTime NgayTao { get; set; } = DateTime.Now;

        [Display(Name = "Đã được xác thực xanh")]
        public bool DaXacThuc { get; set; }

        [Display(Name = "Chưa đọc thông báo cấp tick xanh")]
        public bool ThongBaoTickXanhChuaDoc { get; set; }

        public virtual ICollection<DonHang> DonHangs { get; set; }
        public virtual ICollection<DangKyKhoaHoc> DangKyKhoaHocs { get; set; }
        public virtual ICollection<GioHangChiTiet> GioHangChiTiets { get; set; }
        public virtual ICollection<DanhGia> DanhGias { get; set; }
        public virtual ICollection<BinhLuan> BinhLuans { get; set; }
        public virtual ICollection<TienDoHoc> TienDoHocs { get; set; }
        public virtual ICollection<HoiThoai> HoiThoais { get; set; }
        public virtual ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
    }
}
