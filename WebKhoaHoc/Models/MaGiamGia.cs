using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class MaGiamGia
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã")]
        [StringLength(50)]
        [Display(Name = "Mã giảm giá")]
        public string Ma { get; set; }

        [Range(1, 100, ErrorMessage = "Phần trăm từ 1 đến 100")]
        [Display(Name = "Phần trăm giảm")]
        public int PhanTram { get; set; }

        [Display(Name = "Ngày bắt đầu")]
        public DateTime NgayBatDau { get; set; } = DateTime.Today;

        [Display(Name = "Ngày hết hạn")]
        public DateTime NgayHetHan { get; set; }

        [Display(Name = "Số lượng còn lại")]
        public int SoLuong { get; set; }

        [Display(Name = "Kích hoạt")]
        public bool KichHoat { get; set; } = true;

        [Display(Name = "Công khai với chatbot")]
        public bool CongKhai { get; set; }

        public virtual ICollection<DonHang> DonHangs { get; set; }

        [NotMapped]
        public bool ConHieuLuc
        {
            get { return KichHoat && SoLuong > 0 && DateTime.Now >= NgayBatDau && DateTime.Now <= NgayHetHan; }
        }

        // Thuộc tính mới để đếm số lượt đã dùng
        [NotMapped]
        public int SoLuotDaDung { get; set; }
    }
}