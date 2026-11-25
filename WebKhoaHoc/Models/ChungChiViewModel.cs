namespace WebKhoaHoc.Models;

/// <summary>Dữ liệu điền vào mẫu chứng nhận (Views/ChungChi/Index.cshtml).</summary>
public class ChungChiViewModel
{
    public string TenHocVien { get; set; } = string.Empty;
    public string TenKhoaHoc { get; set; } = string.Empty;
    public DateTime NgayHoanThanh { get; set; }
    public string MaChungChi { get; set; } = string.Empty;
    public TrangThaiChungChi TrangThai { get; set; } = TrangThaiChungChi.HieuLuc;
    public string? LyDoThuHoi { get; set; }
}

/// <summary>Dữ liệu cho trang xác thực chứng nhận công khai (Views/ChungChi/XacThuc.cshtml).</summary>
public class XacThucChungChiViewModel
{
    public string? MaTraCuu { get; set; }
    public bool DaTimKiem { get; set; }
    public bool TimThay { get; set; }
    public string TenHocVien { get; set; } = string.Empty;
    public string TenKhoaHoc { get; set; } = string.Empty;
    public string MaChungChi { get; set; } = string.Empty;
    public DateTime NgayHoanThanh { get; set; }
    public DateTime NgayCap { get; set; }
    public TrangThaiChungChi TrangThai { get; set; }
    public string? LyDoThuHoi { get; set; }
    public DateTime? NgayThuHoi { get; set; }
}
