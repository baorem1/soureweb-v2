using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class LuatAI
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string TenLuat { get; set; } = string.Empty;

        [Required]
        public string NoiDung { get; set; } = string.Empty;

        [StringLength(200)]
        public string PhamVi { get; set; } = "CSKH web";

        public bool KichHoat { get; set; } = true;
        public int ThuTuUuTien { get; set; }
        public DateTime NgayTao { get; set; } = DateTime.Now;
        public DateTime NgayCapNhat { get; set; } = DateTime.Now;

        [StringLength(450)]
        public string? NguoiCapNhatId { get; set; }

        [ForeignKey(nameof(NguoiCapNhatId))]
        public virtual ApplicationUser? NguoiCapNhat { get; set; }
        public virtual ICollection<LuatAILichSu> LichSu { get; set; } = new List<LuatAILichSu>();
    }
}
