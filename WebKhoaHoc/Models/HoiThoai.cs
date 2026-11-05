using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace WebKhoaHoc.Models
{
    /// <summary>Một cuộc hội thoại giữa khách và hệ thống (AI/nhân viên) trên 1 kênh.</summary>
    public class HoiThoai
    {
        public int Id { get; set; }

        [Display(Name = "Kênh")]
        public KenhChat Kenh { get; set; }

        /// <summary>ID người gửi trên nền tảng: PSID (Facebook), open_id (TikTok), sessionId (Web).</summary>
        [Required]
        [StringLength(150)]
        public string MaKhachNenTang { get; set; }

        [StringLength(100)]
        [Display(Name = "Tên khách")]
        public string TenKhach { get; set; }

        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string SoDienThoai { get; set; }

        /// <summary>Nếu khách đã đăng nhập trên web thì liên kết với tài khoản.</summary>
        [StringLength(450)]
        public string? UserId { get; set; }

        public int? CauHinhKenhId { get; set; }

        [Display(Name = "AI đang trả lời")]
        public bool AIDangBat { get; set; } = true;

        [Display(Name = "Trạng thái")]
        public TrangThaiHoiThoai TrangThai { get; set; } = TrangThaiHoiThoai.DangMo;

        public DateTime ThoiGianTao { get; set; } = DateTime.Now;

        public DateTime ThoiGianCapNhat { get; set; } = DateTime.Now;

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        [ForeignKey("CauHinhKenhId")]
        public virtual CauHinhKenh CauHinhKenh { get; set; }

        public virtual ICollection<TinNhan> TinNhans { get; set; }
    }
}
