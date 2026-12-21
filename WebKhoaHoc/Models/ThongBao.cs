using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models;

public enum LoaiThongBao
{
    KhoaHocMoi = 0,
    ThanhToanThanhCong = 1,
    PhanHoiHoTro = 2,
    NhacHocTap = 3,
    DangKyKhoaHoc = 4,
    ThongBaoAdmin = 5
}

public class ThongBao
{
    public int Id { get; set; }

    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;

    public LoaiThongBao Loai { get; set; }

    [Required]
    [StringLength(150)]
    public string TieuDe { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string NoiDung { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string DuongDan { get; set; } = "/";

    [Required]
    [StringLength(200)]
    public string MaSuKien { get; set; } = string.Empty;

    public int? DoiTuongId { get; set; }

    public DateTime NgayTao { get; set; } = DateTime.Now;

    public DateTime? NgayDoc { get; set; }

    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser User { get; set; } = null!;

    public virtual ICollection<ThongBaoTepDinhKem> TepDinhKems { get; set; } = new List<ThongBaoTepDinhKem>();
}

public class ThongBaoTepDinhKem
{
    public int Id { get; set; }

    public int ThongBaoId { get; set; }

    [Required]
    [StringLength(255)]
    public string TenGoc { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string TenLuu { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long KichThuoc { get; set; }

    [ForeignKey(nameof(ThongBaoId))]
    public virtual ThongBao ThongBao { get; set; } = null!;
}
