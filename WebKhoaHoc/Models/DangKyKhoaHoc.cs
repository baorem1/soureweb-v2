using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    /// <summary>Học viên đã sở hữu khóa học nào (tạo sau khi đơn hàng được thanh toán).</summary>
    public class DangKyKhoaHoc
    {
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        public string UserId { get; set; }

        public int KhoaHocId { get; set; }

        [Display(Name = "Ngày đăng ký")]
        public DateTime NgayDangKy { get; set; } = DateTime.Now;

        [Display(Name = "Lần hoạt động gần nhất")]
        public DateTime LastActivityAt { get; set; } = DateTime.Now;

        [Display(Name = "Bài học cuối cùng")]
        public int? BaiHocCuoiCungId { get; set; }

        public int? DonHangId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        [ForeignKey("KhoaHocId")]
        public virtual KhoaHoc KhoaHoc { get; set; }

        [ForeignKey("DonHangId")]
        public virtual DonHang DonHang { get; set; }
    }
}
