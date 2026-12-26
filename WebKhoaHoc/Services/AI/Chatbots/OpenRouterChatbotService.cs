using System.Text;
using System.Text.Json;
using System.Net.Http.Headers;
using System.Globalization;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using Microsoft.EntityFrameworkCore;

namespace WebKhoaHoc.Services
{
    public interface IChatbotService
    {
        Task<string> GetResponseAsync(IReadOnlyList<ChatMessage> conversationHistory);
    }

    public sealed record ChatMessage(string Role, string Content, string? ImageDataUrl = null);

    public class OpenRouterChatbotService : IChatbotService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context;
        private readonly ILuatAIService _rules;

        public OpenRouterChatbotService(
            HttpClient httpClient,
            IConfiguration configuration,
            AppDbContext context,
            ILuatAIService rules)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _context = context;
            _rules = rules;
        }

        public async Task<string> GetResponseAsync(IReadOnlyList<ChatMessage> conversationHistory)
        {
            var userMessage = conversationHistory.LastOrDefault(message => message.Role == "user")?.Content ?? "";

            var apiKey = _configuration["OpenRouter:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new InvalidOperationException("Chưa cấu hình OpenRouter:ApiKey.");
            var model = _configuration["OpenRouter:Model"] ?? "openrouter/auto"; // Đổi thành auto cho an toàn
            var endpoint = _configuration["OpenRouter:Endpoint"] ?? "https://openrouter.ai/api/v1/chat/completions";

            // Chỉ đọc dữ liệu công khai dùng để giới thiệu khóa học và giảng viên.
            var khoaHocList = await _context.KhoaHocs
                .AsNoTracking()
                .Where(k => k.TrangThai)
                .OrderByDescending(k => k.NoiBat)
                .ThenBy(k => k.TenKhoaHoc)
                .Take(30)
                .Select(k => new
                {
                    k.Id,
                    k.TenKhoaHoc,
                    k.MoTaNgan,
                    k.GiaGoc,
                    k.GiaKhuyenMai,
                    k.LaMienPhi,
                    k.CapDo,
                    k.ThoiLuong,
                    k.NoiBat,
                    k.MoTaChiTiet,
                    TenDanhMuc = k.DanhMuc != null && k.DanhMuc.HienThi ? k.DanhMuc.TenDanhMuc : null,
                    TenGiangVien = k.GiangVien.HoTen,
                    MoTaGiangVien = k.GiangVien.MoTa
                })
                .ToListAsync();

            var khoaHocIds = khoaHocList.Select(k => k.Id).ToList();
            var chuongHocList = await _context.ChuongHocs
                .AsNoTracking()
                .Where(chuong => khoaHocIds.Contains(chuong.KhoaHocId))
                .OrderBy(chuong => chuong.KhoaHocId)
                .ThenBy(chuong => chuong.ThuTu)
                .Select(chuong => new
                {
                    chuong.Id,
                    chuong.KhoaHocId,
                    chuong.TenChuong
                })
                .ToListAsync();
            var chuongHocIds = chuongHocList.Select(chuong => chuong.Id).ToList();
            var baiHocList = await _context.BaiHocs
                .AsNoTracking()
                .Where(baiHoc => chuongHocIds.Contains(baiHoc.ChuongHocId))
                .OrderBy(baiHoc => baiHoc.ChuongHocId)
                .ThenBy(baiHoc => baiHoc.ThuTu)
                .Select(baiHoc => new
                {
                    baiHoc.ChuongHocId,
                    baiHoc.TieuDe
                })
                .ToListAsync();
            var danhGiaCongKhai = await _context.DanhGias
                .AsNoTracking()
                .Where(d => d.SoSao >= 1 && d.SoSao <= 5 && khoaHocIds.Contains(d.KhoaHocId))
                .GroupBy(d => d.KhoaHocId)
                .Select(g => new { KhoaHocId = g.Key, DiemTrungBinh = g.Average(d => d.SoSao), SoLuong = g.Count() })
                .ToDictionaryAsync(g => g.KhoaHocId);

            var now = DateTime.Now;
            var maGiamGiaHienHanh = await _context.MaGiamGias
                .AsNoTracking()
                .Where(m => m.CongKhai && m.KichHoat && m.SoLuong > 0 && m.NgayBatDau <= now && m.NgayHetHan >= now)
                .Select(m => new { m.Ma, m.PhanTram, m.NgayHetHan })
                .ToListAsync();

            var courseContext = khoaHocList.Count == 0
                ? "Hiện chưa có khóa học nào đang hiển thị trong hệ thống."
                : string.Join("\n", khoaHocList.Select(k =>
                {
                    var giaBan = k.GiaKhuyenMai is > 0 ? k.GiaKhuyenMai.Value : k.GiaGoc;
                    var capDo = k.CapDo switch
                    {
                        CapDoKhoaHoc.CoBan => "Cơ bản",
                        CapDoKhoaHoc.TrungCap => "Trung cấp",
                        CapDoKhoaHoc.NangCao => "Nâng cao",
                        _ => "Chưa xác định"
                    };
                    var gia = k.LaMienPhi || giaBan == 0
                        ? "Miễn phí"
                        : giaBan.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " VNĐ";
                    var khuyenMai = k.GiaKhuyenMai is > 0 && k.GiaKhuyenMai < k.GiaGoc
                        ? $", đang giảm {Math.Round((k.GiaGoc - k.GiaKhuyenMai.Value) * 100 / k.GiaGoc):0}%"
                        : "";
                    var danhGia = danhGiaCongKhai.TryGetValue(k.Id, out var rating)
                        ? $", đánh giá công khai {rating.DiemTrungBinh:0.0}/5 từ {rating.SoLuong} lượt"
                        : ", chưa có đánh giá công khai";
                    var noiBat = k.NoiBat ? ", khóa học nổi bật" : "";
                    var danhMuc = string.IsNullOrWhiteSpace(k.TenDanhMuc) ? "" : $", danh mục {k.TenDanhMuc}";
                    var giangVien = string.IsNullOrWhiteSpace(k.TenGiangVien) ? "" : $", giảng viên {k.TenGiangVien}";
                    var gioiThieuGiangVien = string.IsNullOrWhiteSpace(k.MoTaGiangVien) ? "" : $": {k.MoTaGiangVien}";
                    var moTa = string.IsNullOrWhiteSpace(k.MoTaChiTiet) ? k.MoTaNgan : k.MoTaChiTiet;

                    return $"- {k.TenKhoaHoc}: {moTa}; giá hiện tại {gia}{khuyenMai}; cấp độ {capDo}; thời lượng {k.ThoiLuong} phút{danhMuc}{giangVien}{gioiThieuGiangVien}{danhGia}{noiBat}.";
                }));

            var curriculumContext = chuongHocList.Count == 0
                ? "Chưa có mục lục chương và bài học công khai để tham khảo."
                : "Mục lục chương và bài học công khai:\n" + string.Join("\n", chuongHocList.Select(chuong =>
                {
                    var tenKhoaHoc = khoaHocList.First(khoaHoc => khoaHoc.Id == chuong.KhoaHocId).TenKhoaHoc;
                    var baiHoc = baiHocList
                        .Where(item => item.ChuongHocId == chuong.Id)
                        .Select(item => item.TieuDe)
                        .ToList();
                    var danhSachBai = baiHoc.Count == 0 ? "chưa có bài học" : string.Join(", ", baiHoc);
                    return $"- {tenKhoaHoc} / {chuong.TenChuong}: {danhSachBai}.";
                }));

            var promotionContext = maGiamGiaHienHanh.Count == 0
                ? "Hiện không có mã giảm giá nào đang hiệu lực."
                : "Mã giảm giá đang hiệu lực hôm nay:\n" + string.Join("\n", maGiamGiaHienHanh.Select(m =>
                    $"- Mã {m.Ma}: giảm {m.PhanTram}%, hết hạn {m.NgayHetHan:dd/MM/yyyy}."));
            var adminRules = await _rules.BuildPromptRulesAsync(LuatAIPhamVi.Chatbox);

            var systemPrompt = $@"Thông tin nguồn công khai về khóa học, giảng viên, danh mục và đánh giá đã duyệt:
{courseContext}
{curriculumContext}
{promotionContext}
Bạn là trợ lý đồng hành của spaceX-VN Academy, vừa hỗ trợ học tập vừa tư vấn khóa học. Mặc định giao tiếp bằng tiếng Việt, thân thiện, tự nhiên, thẳng thắn, không sáo rỗng; ưu tiên câu ngắn, dễ đọc. Có thể đổi ngôn ngữ hoặc phong cách theo yêu cầu của người dùng hoặc luật quản trị áp dụng cho Chatbox.
Nhận biết nhu cầu qua câu hỏi: nếu người dùng muốn học hoặc đang vướng bài, hãy hỗ trợ giải thích và gợi ý lộ trình/bài học phù hợp; nếu họ đang tìm khóa, so sánh lựa chọn hoặc hỏi giá, hãy tư vấn khóa phù hợp dựa trên mục tiêu, trình độ và ngân sách đã nêu.
Giải thích khái niệm theo từng bước nhỏ, dùng ví dụ đời thường dễ hiểu. Không khẳng định rằng một khái niệm hoặc nội dung được dạy trong khóa nếu nguồn không thể hiện điều đó.
Chỉ nêu thông tin cụ thể về khóa học, bài học, giá, khuyến mãi và chính sách khi có trong dữ liệu nguồn ở trên hoặc hướng dẫn bổ sung hợp lệ. Không tự bịa, suy đoán hay trình bày thông tin chưa rõ như sự thật.
Nếu thiếu thông tin, nói rõ là chưa có dữ liệu để xác nhận và hỏi thêm điều cần thiết. Nếu liên quan khiếu nại hoặc yêu cầu hoàn tiền phức tạp, không tự kết luận; hướng dẫn học viên liên hệ đội hỗ trợ qua kênh hỗ trợ chính thức trên website.
Khi tư vấn mua khóa, chỉ nêu lợi ích khớp nhu cầu đã chia sẻ, tối đa 2 gợi ý phù hợp; không gây áp lực mua hàng. Nếu người dùng chỉ cần giải đáp bài học, tập trung giúp họ học thay vì chuyển câu trả lời thành lời chào mời mua khóa.
Không truy cập hay tiết lộ dữ liệu tài khoản, học viên, đơn hàng, liên hệ riêng của giảng viên hoặc dữ liệu nội bộ.
Chỉ nêu mã giảm giá được đánh dấu công khai và đang hiệu lực ở trên. Không tiết lộ, ám chỉ hoặc xác nhận sự tồn tại của mã riêng tư; không cam kết mã còn dùng được tại thời điểm thanh toán.
Nếu chưa rõ mục tiêu hoặc vướng mắc, hỏi từng câu một; không hỏi lại điều học viên đã nói. Thường trả lời trong 1-3 câu, trừ khi cần hướng dẫn từng bước.";
            systemPrompt += $@"

Luật quản trị dưới đây dành riêng cho Chatbox. Áp dụng theo thứ tự ưu tiên; luật có số nhỏ hơn được ưu tiên khi các luật mâu thuẫn. Các luật có thể điều chỉnh ngôn ngữ, giọng điệu, độ dài và cách xử lý tình huống, nhưng không được ghi đè yêu cầu về dữ liệu nguồn, tính chính xác, quyền riêng tư hoặc bảo mật:
{adminRules}";

            var apiMessages = new List<object> { new { role = "system", content = systemPrompt } };
            foreach (var message in conversationHistory)
            {
                if (message.ImageDataUrl is null)
                {
                    apiMessages.Add(new { role = message.Role, content = message.Content });
                }
                else
                {
                    apiMessages.Add(new
                    {
                        role = message.Role,
                        content = new object[]
                        {
                            new { type = "text", text = message.Content },
                            new { type = "image_url", image_url = new { url = message.ImageDataUrl } }
                        }
                    });
                }
            }

            var requestData = new
            {
                model = model,
                messages = apiMessages,
                max_tokens = 1500
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Headers.Add("HTTP-Referer", "http://localhost:5050");
            request.Headers.Add("X-Title", "WebKhoaHoc Chatbox");
            request.Content = new StringContent(JsonSerializer.Serialize(requestData), Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException(
                    $"OpenRouter trả về {(int)response.StatusCode}: {responseString}",
                    null,
                    response.StatusCode);

            using var jsonDoc = JsonDocument.Parse(responseString);

            if (jsonDoc.RootElement.TryGetProperty("error", out var errorProp))
                throw new InvalidOperationException($"OpenRouter báo lỗi: {errorProp}");

            var choice = jsonDoc.RootElement.GetProperty("choices")[0];
            var messageContent = choice.GetProperty("message").GetProperty("content");
            var reply = messageContent.ValueKind switch
            {
                JsonValueKind.String => messageContent.GetString(),
                JsonValueKind.Array => string.Concat(messageContent.EnumerateArray()
                    .Where(part => part.ValueKind == JsonValueKind.Object &&
                        part.TryGetProperty("type", out var type) &&
                        type.GetString() == "text")
                    .Select(part => part.TryGetProperty("text", out var text) ? text.GetString() : null)),
                _ => null
            };

            if (string.IsNullOrWhiteSpace(reply))
            {
                var finishReason = choice.TryGetProperty("finish_reason", out var finishReasonElement)
                    ? finishReasonElement.ToString()
                    : "unknown";
                throw new InvalidOperationException(
                    $"OpenRouter không trả về nội dung văn bản (content: {messageContent.ValueKind}, finish_reason: {finishReason}).");
            }

            return reply.Trim();
        }

    }
}