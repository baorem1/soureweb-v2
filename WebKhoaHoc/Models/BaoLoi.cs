using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class BaoLoi
    {
        public int Id { get; set; }
        [StringLength(450)]
        public string? UserId { get; set; }
        [Required]
        [StringLength(200)]
        public string LoaiLoi { get; set; } = "Gặp vấn đề";
        [Required]
        [StringLength(2000)]
        public string MoTa { get; set; } = string.Empty;
        [StringLength(500)]
        public string? UrlTrang { get; set; }
        [StringLength(500)]
        public string? AnhDinhKem { get; set; }
        public TrangThaiBaoLoi TrangThai { get; set; } = TrangThaiBaoLoi.DangXuLy;
        public UuTienBaoLoi UuTien { get; set; } = UuTienBaoLoi.BinhThuong;
        public DateTime NgayTao { get; set; } = DateTime.Now;
        public DateTime NgayCapNhat { get; set; } = DateTime.Now;
        [StringLength(2000)]
        public string? PhanHoiAdmin { get; set; }
        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }
    }

    public enum TrangThaiBaoLoi
    {
        Moi = 0,
        DangXuLy = 1,
        DaPhanHoi = 2,
        DaDong = 3
    }

    public enum UuTienBaoLoi
    {
        Thap = 0,
        BinhThuong = 1,
        Cao = 2,
        Khancap = 3
    }
}
