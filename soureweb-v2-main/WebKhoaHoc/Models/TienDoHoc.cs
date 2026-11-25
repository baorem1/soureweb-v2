using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace WebKhoaHoc.Models
{
    public class TienDoHoc
    {
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        public string UserId { get; set; }

        public int BaiHocId { get; set; }

        public bool DaHoanThanh { get; set; }

        public DateTime? NgayHoanThanh { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        [ForeignKey("BaiHocId")]
        public virtual BaiHoc BaiHoc { get; set; }
    }
}
