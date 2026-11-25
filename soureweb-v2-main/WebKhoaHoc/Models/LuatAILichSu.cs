using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class LuatAILichSu
    {
        public int Id { get; set; }
        public int LuatAIId { get; set; }

        [Required, StringLength(200)]
        public string TenLuat { get; set; } = string.Empty;

        [Required]
        public string NoiDung { get; set; } = string.Empty;

        [StringLength(200)]
        public string PhamVi { get; set; } = string.Empty;

        public bool KichHoat { get; set; }
        public int ThuTuUuTien { get; set; }
        public string HanhDong { get; set; } = "Cập nhật";
        public DateTime ThoiGian { get; set; } = DateTime.Now;

        [StringLength(450)]
        public string? NguoiThucHienId { get; set; }

        [ForeignKey(nameof(LuatAIId))]
        public virtual LuatAI? LuatAI { get; set; }

        [ForeignKey(nameof(NguoiThucHienId))]
        public virtual ApplicationUser? NguoiThucHien { get; set; }
    }
}
