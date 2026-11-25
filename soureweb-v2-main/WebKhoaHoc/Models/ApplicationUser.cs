using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace WebKhoaHoc.Models
{
    /// <summary>Tài khoản người dùng (học viên / admin) - mở rộng từ ASP.NET Core Identity.</summary>
    public class ApplicationUser : IdentityUser
    {
        [Display(Name = "Họ tên")]
        [StringLength(100)]
        public string HoTen { get; set; }

        [Display(Name = "Ảnh đại diện")]
        [StringLength(300)]
        public string? AnhDaiDien { get; set; }

        [Display(Name = "Đồng ý công khai tên và ảnh đại diện khi tốt nghiệp")]
        public bool DongYCongKhaiTotNghiep { get; set; }

        [Display(Name = "Ngày sinh")]
        public DateTime? NgaySinh { get; set; }

        [Display(Name = "Ngày tạo")]
        public DateTime NgayTao { get; set; } = DateTime.Now;

        public virtual ICollection<DonHang> DonHangs { get; set; }
        public virtual ICollection<DangKyKhoaHoc> DangKyKhoaHocs { get; set; }
        public virtual ICollection<GioHangChiTiet> GioHangChiTiets { get; set; }
        public virtual ICollection<DanhGia> DanhGias { get; set; }
        public virtual ICollection<TienDoHoc> TienDoHocs { get; set; }
        public virtual ICollection<HoiThoai> HoiThoais { get; set; }
    }
}
