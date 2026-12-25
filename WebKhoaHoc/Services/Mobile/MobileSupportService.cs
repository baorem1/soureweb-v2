using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using WebKhoaHoc.Models;
using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public sealed class MobileSupportService : IMobileSupportService
{
    private const int MessagePageSize = 100;
    private const string ImageMarkerPrefix = "[[image:";

    private readonly AppDbContext _dbContext;

    public MobileSupportService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<MobileSupportConversationResponse?> GetOrCreateConversationAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var visitorKey = GetVisitorKey(userId);
        var conversation = await _dbContext.HoiThoais
            .Where(item =>
                item.UserId == userId &&
                item.Kenh == KenhChat.Mobile &&
                item.MaKhachNenTang == visitorKey &&
                item.TrangThai != TrangThaiHoiThoai.DaDong)
            .OrderByDescending(item => item.ThoiGianCapNhat)
            .FirstOrDefaultAsync(cancellationToken);

        if (conversation is null)
        {
            var user = await _dbContext.Users
                .AsNoTracking()
                .Where(item => item.Id == userId)
                .Select(item => new { item.HoTen, item.PhoneNumber })
                .FirstOrDefaultAsync(cancellationToken);
            if (user is null)
                return null;

            var now = DateTime.Now;
            conversation = new HoiThoai
            {
                Kenh = KenhChat.Mobile,
                MaKhachNenTang = visitorKey,
                TenKhach = string.IsNullOrWhiteSpace(user.HoTen)
                    ? "Học viên mobile"
                    : user.HoTen,
                SoDienThoai = user.PhoneNumber ?? string.Empty,
                UserId = userId,
                AIDangBat = false,
                TrangThai = TrangThaiHoiThoai.DangMo,
                ThoiGianTao = now,
                ThoiGianCapNhat = now
            };
            _dbContext.HoiThoais.Add(conversation);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var messages = await GetConversationMessagesAsync(
            conversation.Id,
            null,
            cancellationToken);
        return new MobileSupportConversationResponse(
            conversation.Id,
            MapStatus(conversation.TrangThai),
            messages);
    }

    public async Task<IReadOnlyList<MobileSupportMessageResponse>?> GetMessagesAsync(
        string userId,
        int conversationId,
        int? afterId,
        CancellationToken cancellationToken)
    {
        var ownsConversation = await _dbContext.HoiThoais
            .AnyAsync(
                item =>
                    item.Id == conversationId &&
                    item.UserId == userId &&
                    item.Kenh == KenhChat.Mobile,
                cancellationToken);
        if (!ownsConversation)
            return null;

        return await GetConversationMessagesAsync(
            conversationId,
            afterId,
            cancellationToken);
    }

    public async Task<MobileSupportMessageResponse?> SendMessageAsync(
        string userId,
        int conversationId,
        string content,
        CancellationToken cancellationToken)
    {
        var conversation = await _dbContext.HoiThoais
            .FirstOrDefaultAsync(
                item =>
                    item.Id == conversationId &&
                    item.UserId == userId &&
                    item.Kenh == KenhChat.Mobile,
                cancellationToken);
        if (conversation is null || conversation.TrangThai == TrangThaiHoiThoai.DaDong)
            return null;

        var now = DateTime.Now;
        var message = new TinNhan
        {
            HoiThoaiId = conversation.Id,
            VaiTro = VaiTroTinNhan.KhachHang,
            NoiDung = content.Trim(),
            DaGui = true,
            LoiGui = string.Empty,
            MaTinNhanNenTang = string.Empty,
            MoHinhAI = string.Empty,
            ThoiGian = now
        };
        conversation.AIDangBat = false;
        conversation.TrangThai = TrangThaiHoiThoai.CanNhanVien;
        conversation.ThoiGianCapNhat = now;
        _dbContext.TinNhans.Add(message);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapMessage(message);
    }

    public async Task<MobileBugReportResponse> CreateBugReportAsync(
        string userId,
        CreateMobileBugReportRequest request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var report = new BaoLoi
        {
            UserId = userId,
            LoaiLoi = request.Category.Trim(),
            MoTa = request.Description.Trim(),
            UrlTrang = string.IsNullOrWhiteSpace(request.PageUrl)
                ? "Ứng dụng mobile"
                : request.PageUrl.Trim(),
            TrangThai = TrangThaiBaoLoi.DangXuLy,
            UuTien = UuTienBaoLoi.BinhThuong,
            NgayTao = now,
            NgayCapNhat = now
        };
        _dbContext.BaoLois.Add(report);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapBugReport(report);
    }

    private async Task<IReadOnlyList<MobileSupportMessageResponse>> GetConversationMessagesAsync(
        int conversationId,
        int? afterId,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.TinNhans
            .AsNoTracking()
            .Where(item => item.HoiThoaiId == conversationId);
        if (afterId.HasValue)
            query = query.Where(item => item.Id > afterId.Value);

        var messages = await query
            .OrderByDescending(item => item.Id)
            .Take(MessagePageSize)
            .ToListAsync(cancellationToken);
        return messages
            .OrderBy(item => item.Id)
            .Select(MapMessage)
            .ToArray();
    }

    private static MobileSupportMessageResponse MapMessage(TinNhan message)
    {
        var content = message.NoiDung;
        if (content.StartsWith(ImageMarkerPrefix, StringComparison.Ordinal))
        {
            var markerEnd = content.IndexOf("]]", StringComparison.Ordinal);
            content = markerEnd < 0
                ? "Đã gửi hình ảnh."
                : content[(markerEnd + 2)..].Trim();
            if (string.IsNullOrWhiteSpace(content))
                content = "Đã gửi hình ảnh.";
        }

        var senderRole = message.VaiTro switch
        {
            VaiTroTinNhan.KhachHang => "customer",
            VaiTroTinNhan.NhanVien => "staff",
            VaiTroTinNhan.AI => "ai",
            _ => "system"
        };
        return new MobileSupportMessageResponse(
            message.Id,
            senderRole,
            content,
            new DateTimeOffset(message.ThoiGian));
    }

    private static MobileBugReportResponse MapBugReport(BaoLoi report)
    {
        var (status, statusLabel) = report.TrangThai switch
        {
            TrangThaiBaoLoi.Moi => ("new", "Mới tiếp nhận"),
            TrangThaiBaoLoi.DangXuLy => ("inProgress", "Đang xử lý"),
            TrangThaiBaoLoi.DaPhanHoi => ("answered", "Đã phản hồi"),
            TrangThaiBaoLoi.DaDong => ("closed", "Đã đóng"),
            _ => ("unknown", "Không xác định")
        };
        return new MobileBugReportResponse(
            report.Id,
            report.LoaiLoi,
            report.MoTa,
            status,
            statusLabel,
            report.PhanHoiAdmin,
            new DateTimeOffset(report.NgayTao),
            new DateTimeOffset(report.NgayCapNhat));
    }

    private static string MapStatus(TrangThaiHoiThoai status) => status switch
    {
        TrangThaiHoiThoai.DangMo => "open",
        TrangThaiHoiThoai.CanNhanVien => "waitingForStaff",
        TrangThaiHoiThoai.DaDong => "closed",
        _ => "unknown"
    };

    private static string GetVisitorKey(string userId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(userId));
        return $"mobile:{Convert.ToHexString(hash)}";
    }
}
