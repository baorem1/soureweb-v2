using System.ComponentModel.DataAnnotations;

namespace WebKhoaHoc.Models.ViewModels
{
    public class FacebookPagePostInputModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung bài đăng.")]
        [StringLength(5000, ErrorMessage = "Nội dung không được vượt quá 5000 ký tự.")]
        public string Message { get; set; } = string.Empty;
    }
}
