using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace WebKhoaHoc.Models.ViewModels;

public sealed class ThongBaoBroadcastViewModel
{
    [Required, StringLength(150)]
    public string TieuDe { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string NoiDung { get; set; } = string.Empty;

    public List<IFormFile> TepDinhKems { get; set; } = [];
}
