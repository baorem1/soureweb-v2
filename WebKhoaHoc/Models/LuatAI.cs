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

        [Required, StringLength(200)]
        [RegularExpression(@"^(Chatbox|Chatpage|YouTube|GeminiStats|AllBots)$", ErrorMessage = "Phạm vi luật AI không hợp lệ.")]
        public string PhamVi { get; set; } = LuatAIPhamVi.Chatbox;

        public bool KichHoat { get; set; } = true;

        [Range(0, 10000, ErrorMessage = "Thứ tự ưu tiên phải từ 0 đến 10000.")]
        public int ThuTuUuTien { get; set; }
        public DateTime NgayTao { get; set; } = DateTime.Now;
        public DateTime NgayCapNhat { get; set; } = DateTime.Now;

        [StringLength(450)]
        public string? NguoiCapNhatId { get; set; }

        [ForeignKey(nameof(NguoiCapNhatId))]
        public virtual ApplicationUser? NguoiCapNhat { get; set; }
        public virtual ICollection<LuatAILichSu> LichSu { get; set; } = new List<LuatAILichSu>();
    }

    public static class LuatAIPhamVi
    {
        public const string Chatbox = "Chatbox";
        public const string Chatpage = "Chatpage";
        public const string YouTube = "YouTube";
        public const string GeminiStats = "GeminiStats";
        public const string AllBots = "AllBots";

        private static readonly string[] LegacySharedScopes =
        [
            "Mọi hội thoại",
            "CSKH",
            "CSKH web"
        ];

        public static bool IsValid(string? scope) =>
            scope is Chatbox or Chatpage or YouTube or GeminiStats or AllBots;

        public static bool IsBotScope(string? scope) =>
            scope is Chatbox or Chatpage or YouTube or GeminiStats;

        public static bool IsLegacyShared(string? scope) =>
            scope != null && LegacySharedScopes.Contains(scope, StringComparer.OrdinalIgnoreCase);

        public static string GetDisplayName(string scope) => scope switch
        {
            Chatbox => "Chatbox · khung chat trên website",
            Chatpage => "Chatpage · Facebook Messenger",
            YouTube => "YouTube · trả lời bình luận",
            GeminiStats => "Gemini thống kê · bảng điều khiển Admin",
            AllBots => "Tất cả bot · Chatbox, Chatpage, Gemini thống kê và YouTube",
            "Mọi hội thoại" or "CSKH" or "CSKH web" => "Chatbox + Chatpage · luật cũ",
            _ => scope
        };
    }
}
