using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class ChungChi
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Mã chứng nhận")]
        public string MaChungChi { get; set; } = string.Empty;

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        [Required]
        public int KhoaHocId { get; set; }

        [ForeignKey("KhoaHocId")]
        public virtual KhoaHoc? KhoaHoc { get; set; }

        [Required]
        [StringLength(150)]
        [Display(Name = "Tên học viên")]
        public string TenHocVien { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        [Display(Name = "Tên khóa học")]
        public string TenKhoaHoc { get; set; } = string.Empty;

        [Display(Name = "Ngày hoàn thành")]
        public DateTime NgayHoanThanh { get; set; }

        [Display(Name = "Ngày cấp")]
        public DateTime NgayCap { get; set; } = DateTime.Now;

        [Display(Name = "Trạng thái")]
        public TrangThaiChungChi TrangThai { get; set; } = TrangThaiChungChi.HieuLuc;

        [StringLength(500)]
        [Display(Name = "Lý do thu hồi")]
        public string? LyDoThuHoi { get; set; }

        [Display(Name = "Ngày thu hồi")]
        public DateTime? NgayThuHoi { get; set; }
    }
}

