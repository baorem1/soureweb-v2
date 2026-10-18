using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class ChuongHoc
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên chương")]
        [StringLength(200)]
        [Display(Name = "Tên chương")]
        public string TenChuong { get; set; }

        [Display(Name = "Thứ tự")]
        public int ThuTu { get; set; }

        [Display(Name = "Khóa học")]
        public int KhoaHocId { get; set; }

        [ForeignKey("KhoaHocId")]
        public virtual KhoaHoc KhoaHoc { get; set; }

        public virtual ICollection<BaiHoc> BaiHocs { get; set; }
    }
}
