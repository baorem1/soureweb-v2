using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class KhoaHoc
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên khóa học")]
        [StringLength(200)]
        [Display(Name = "Tên khóa học")]
        public string TenKhoaHoc { get; set; }

        [StringLength(200)]
        [Display(Name = "Đường dẫn thân thiện (slug)")]
        public string Slug { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả ngắn")]
        public string MoTaNgan { get; set; }

        [Display(Name = "Mô tả chi tiết")]
        public string? MoTaChiTiet { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá không hợp lệ")]
        [Display(Name = "Giá gốc")]
        public decimal GiaGoc { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá không hợp lệ")]
        [Display(Name = "Giá khuyến mãi")]
        public decimal? GiaKhuyenMai { get; set; }

        [StringLength(300)]
        [Display(Name = "Ảnh bìa")]
        public string? AnhBia { get; set; }

        [Display(Name = "Cấp độ")]
        public CapDoKhoaHoc CapDo { get; set; }

        [Display(Name = "Tổng thời lượng (phút)")]
        public int ThoiLuong { get; set; }

        [Display(Name = "Hiển thị")]
        public bool TrangThai { get; set; } = true;

        [Display(Name = "Nổi bật")]
        public bool NoiBat { get; set; }

        [Display(Name = "Miễn phí")]
        public bool LaMienPhi { get; set; }

        [Display(Name = "Ngày tạo")]
        public DateTime NgayTao { get; set; } = DateTime.Now;

        [Display(Name = "Danh mục")]
        public int DanhMucId { get; set; }

        [Display(Name = "Giảng viên")]
        public int GiangVienId { get; set; }

        [ForeignKey("DanhMucId")]
        public virtual DanhMuc DanhMuc { get; set; }

        [ForeignKey("GiangVienId")]
        public virtual GiangVien GiangVien { get; set; }

        public virtual ICollection<ChuongHoc> ChuongHocs { get; set; }
        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; }
        public virtual ICollection<DangKyKhoaHoc> DangKyKhoaHocs { get; set; }
        public virtual ICollection<DanhGia> DanhGias { get; set; }
        public virtual ICollection<BinhLuan> BinhLuans { get; set; }
        public virtual ICollection<GioHangChiTiet> GioHangChiTiets { get; set; }
        public virtual ICollection<KienThucAI> KienThucAIs { get; set; }

        /// <summary>Giá bán thực tế (ưu tiên giá khuyến mãi nếu có).</summary>
        [NotMapped]
        public decimal GiaBan
        {
            get { return (GiaKhuyenMai.HasValue && GiaKhuyenMai.Value > 0) ? GiaKhuyenMai.Value : GiaGoc; }
        }
    }
}
