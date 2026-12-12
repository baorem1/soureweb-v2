using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class BinhLuan
    {
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        public string UserId { get; set; } = string.Empty;

        public int KhoaHocId { get; set; }

        [Required]
        [StringLength(1000)]
        [Display(Name = "Nội dung bình luận")]
        public string NoiDung { get; set; } = string.Empty;

        [Display(Name = "Ngày bình luận")]
        public DateTime NgayBinhLuan { get; set; } = DateTime.Now;

        [Display(Name = "Bình luận cha")]
        public int? ParentId { get; set; }

        [Display(Name = "Duyệt hiển thị")]
        public bool DaDuyet { get; set; } = true;

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; } = null!;

        [ForeignKey("KhoaHocId")]
        public virtual KhoaHoc KhoaHoc { get; set; } = null!;
    }
}
