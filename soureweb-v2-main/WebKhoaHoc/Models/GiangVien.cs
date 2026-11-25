using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models
{
    public class GiangVien
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên giảng viên")]
        [StringLength(100)]
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; }

        [StringLength(1000)]
        [Display(Name = "Giới thiệu")]
        public string MoTa { get; set; }    

        [StringLength(300)]
        [Display(Name = "Ảnh đại diện")]
        public string? AnhDaiDien { get; set; }

        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; }

        public virtual ICollection<KhoaHoc> KhoaHocs { get; set; }
    }
}
