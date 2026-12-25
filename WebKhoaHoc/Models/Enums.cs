namespace WebKhoaHoc.Models
{
    /// <summary>Kênh khách hàng nhắn tin.</summary>
    public enum KenhChat
    {
        Web = 0,
        Facebook = 1,
        TikTok = 2,
        Mobile = 3
    }

    /// <summary>Ai là người gửi tin nhắn.</summary>
    public enum VaiTroTinNhan
    {
        KhachHang = 0,
        AI = 1,
        NhanVien = 2
    }

    public enum TrangThaiDonHang
    {
        ChoThanhToan = 0,
        DaThanhToan = 1,
        DaHuy = 2,
        ChoAdminDuyet = 3,
        DaDuyet = 4
    }

    public enum CapDoKhoaHoc
    {
        CoBan = 0,
        TrungCap = 1,
        NangCao = 2
    }

    public enum TrangThaiHoiThoai
    {
        DangMo = 0,
        CanNhanVien = 1,   // AI chuyển cho nhân viên xử lý
        DaDong = 2
    }

    public enum TrangThaiChungChi
    {
        HieuLuc = 1,
        ThuHoi = 2
    }
}
