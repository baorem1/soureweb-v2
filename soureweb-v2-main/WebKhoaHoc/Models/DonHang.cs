using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebKhoaHoc.Models
{
    public class DonHang
    {
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        public string UserId { get; set; }

        [Display(Name = "Ngày đặt")]
        public DateTime NgayDat { get; set; } = DateTime.Now;

        [Display(Name = "Tổng tiền gốc")]
        public decimal TongTien { get; set; }

        [Display(Name = "Giảm giá")]
        public decimal SoTienGiam { get; set; }

        [Display(Name = "Thành tiền")]
        public decimal ThanhTien { get; set; }

        [Display(Name = "Trạng thái")]
        public TrangThaiDonHang TrangThai { get; set; } = TrangThaiDonHang.ChoThanhToan;

        [StringLength(50)]
        [Display(Name = "Phương thức thanh toán")]
        public string PhuongThucThanhToan { get; set; }   // VD: Chuyển khoản, MoMo, VNPay

        [StringLength(100)]
        [Display(Name = "Mã giao dịch")]
        public string MaGiaoDich { get; set; }

        [Display(Name = "Ngày thanh toán")]
        public DateTime? NgayThanhToan { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú")]
        public string GhiChu { get; set; }

        public int? MaGiamGiaId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        [ForeignKey("MaGiamGiaId")]
        public virtual MaGiamGia MaGiamGia { get; set; }

        public virtual ICollection<ChiTietDonHang> ChiTiets { get; set; }
        // THÊM CÁC TRƯỜNG THÔNG TIN XUẤT HÓA ĐƠN
        [StringLength(100)]
        [Display(Name = "Họ tên người nhận")]
        public string? HoTenNguoiNhan { get; set; }

        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string? SoDienThoaiNguoiNhan { get; set; }

        [StringLength(100)]
        [Display(Name = "Email")]
        public string? EmailNguoiNhan { get; set; }

        [StringLength(500)]
        [Display(Name = "Địa chỉ xuất hóa đơn")]
        public string? DiaChiXuatHoaDon { get; set; }
    }

    public class ChiTietDonHang
    {
        public int Id { get; set; }

        public int DonHangId { get; set; }

        public int KhoaHocId { get; set; }

        [Display(Name = "Đơn giá")]
        public decimal DonGia { get; set; }   // lưu giá tại thời điểm mua

        [ForeignKey("DonHangId")]
        public virtual DonHang DonHang { get; set; }

        [ForeignKey("KhoaHocId")]
        public virtual KhoaHoc KhoaHoc { get; set; }
    }
}
