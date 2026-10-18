using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models
{
    /// <summary>Danh mục: Word, Excel, PowerPoint, Tin học cơ bản...</summary>
    public class DanhMuc
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
        [StringLength(100)]
        [Display(Name = "Tên danh mục")]
        public string TenDanhMuc { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string MoTa { get; set; }

        [Display(Name = "Hiển thị")]
        public bool HienThi { get; set; } = true;

        public virtual ICollection<KhoaHoc> KhoaHocs { get; set; }
    }
}
