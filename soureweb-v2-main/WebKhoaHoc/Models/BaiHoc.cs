using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class BaiHoc
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tiêu đề bài học")]
        [StringLength(200)]
        [Display(Name = "Tiêu đề")]
        public string TieuDe { get; set; }

        [StringLength(500)]
        [Display(Name = "Link video")]
        public string? VideoUrl { get; set; }

        [Display(Name = "Nội dung")]
        public string? NoiDung { get; set; }

        [Display(Name = "Thời lượng (phút)")]
        public int ThoiLuong { get; set; }

        [Display(Name = "Thứ tự")]
        public int ThuTu { get; set; }

        [Display(Name = "Cho học thử miễn phí")]
        public bool HocThu { get; set; }

        [Display(Name = "Chương")]
        public int ChuongHocId { get; set; }

        [ForeignKey("ChuongHocId")]
        public virtual ChuongHoc ChuongHoc { get; set; }

        public virtual ICollection<TaiLieu> TaiLieus { get; set; }
        public virtual ICollection<TienDoHoc> TienDoHocs { get; set; }
    }
}
