using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class TinNhan
    {
        public int Id { get; set; }

        public int HoiThoaiId { get; set; }

        public int? TraLoiChoTinNhanId { get; set; }

        [Display(Name = "Người gửi")]
        public VaiTroTinNhan VaiTro { get; set; }

        [Required]
        [Display(Name = "Nội dung")]
        public string NoiDung { get; set; } = string.Empty;

        /// <summary>ID tin nhắn gốc trên Facebook/TikTok, dùng để chống xử lý trùng khi webhook gửi lại.</summary>
        [StringLength(200)]
        public string MaTinNhanNenTang { get; set; } = string.Empty;

        public DateTime ThoiGian { get; set; } = DateTime.Now;

        [Display(Name = "Đã gửi tới khách")]
        public bool DaGui { get; set; } = true;

        [StringLength(500)]
        [Display(Name = "Lỗi gửi (nếu có)")]
        public string LoiGui { get; set; } = string.Empty;

        [Display(Name = "Tên mô hình AI")]
        [StringLength(100)]
        public string MoHinhAI { get; set; } = string.Empty;

        [Display(Name = "Số token dùng")]
        public int? SoToken { get; set; }

        [ForeignKey("HoiThoaiId")]
        public virtual HoiThoai HoiThoai { get; set; }
    }
}
