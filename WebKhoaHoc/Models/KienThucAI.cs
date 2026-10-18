using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace WebKhoaHoc.Models
{
    /// <summary>
    /// Kho kiến thức/FAQ để cung cấp cho AI khi trả lời (học phí, lịch học, chính sách hoàn tiền...).
    /// Có thể gắn với 1 khóa học cụ thể hoặc để trống nếu là kiến thức chung.
    /// </summary>
    public class KienThucAI
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập câu hỏi / chủ đề")]
        [StringLength(300)]
        [Display(Name = "Câu hỏi / chủ đề")]
        public string CauHoi { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung trả lời")]
        [Display(Name = "Nội dung trả lời")]
        public string TraLoi { get; set; }

        [StringLength(300)]
        [Display(Name = "Từ khóa (cách nhau bởi dấu phẩy)")]
        public string TuKhoa { get; set; }

        [Display(Name = "Khóa học liên quan")]
        public int? KhoaHocId { get; set; }

        [Display(Name = "Kích hoạt")]
        public bool KichHoat { get; set; } = true;

        public DateTime NgayCapNhat { get; set; } = DateTime.Now;

        [ForeignKey("KhoaHocId")]
        public virtual KhoaHoc KhoaHoc { get; set; }
    }
}
