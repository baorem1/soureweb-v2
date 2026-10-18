using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    /// <summary>Mỗi dòng là 1 khóa học trong giỏ hàng của 1 người dùng.</summary>
    public class GioHangChiTiet
    {
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        public string UserId { get; set; }

        public int KhoaHocId { get; set; }

        public DateTime NgayThem { get; set; } = DateTime.Now;

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        [ForeignKey("KhoaHocId")]
        public virtual KhoaHoc KhoaHoc { get; set; }
    }
}
