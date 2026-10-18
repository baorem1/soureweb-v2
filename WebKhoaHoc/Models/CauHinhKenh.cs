using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models
{
    /// <summary>Cấu hình kết nối từng kênh chat: Web widget, Facebook Page, TikTok.</summary>
    public class CauHinhKenh
    {
        public int Id { get; set; }

        [Display(Name = "Kênh")]
        public KenhChat Kenh { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Tên hiển thị")]
        public string TenKenh { get; set; }

        [StringLength(100)]
        [Display(Name = "Page ID / Account ID")]
        public string MaTaiKhoan { get; set; }

        [StringLength(1000)]
        [Display(Name = "Access Token")]
        public string AccessToken { get; set; }       // nên mã hóa khi lưu thật

        [StringLength(200)]
        [Display(Name = "Verify Token (webhook)")]
        public string VerifyToken { get; set; }

        [StringLength(200)]
        [Display(Name = "App Secret")]
        public string AppSecret { get; set; }

        [Display(Name = "Tự động trả lời bằng AI")]
        public bool BatAI { get; set; } = true;

        [Display(Name = "Kích hoạt")]
        public bool KichHoat { get; set; } = true;

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public virtual ICollection<HoiThoai> HoiThoais { get; set; }
    }
}
