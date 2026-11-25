using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    /// <summary>File đính kèm của bài học (bài tập, file Excel mẫu...).</summary>
    public class TaiLieu
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        [Display(Name = "Tên tài liệu")]
        public string TenFile { get; set; }

        [Required]
        [StringLength(500)]
        [Display(Name = "Đường dẫn")]
        public string DuongDan { get; set; }

        public int BaiHocId { get; set; }

        [ForeignKey("BaiHocId")]
        public virtual BaiHoc BaiHoc { get; set; }
    }
}
