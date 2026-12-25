using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebKhoaHoc.Models.Api;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Controllers;

/// <summary>Báo cáo lỗi và hội thoại hỗ trợ cho ứng dụng mobile.</summary>
[ApiController]
[Route("api/mobile/support")]
[Authorize(AuthenticationSchemes = MobileAuthDefaults.BearerScheme)]
public sealed class MobileSupportController : ControllerBase
{
    private readonly IMobileSupportService _supportService;

    public MobileSupportController(IMobileSupportService supportService)
    {
        _supportService = supportService;
    }

    /// <summary>Gửi báo cáo lỗi để quản trị viên tiếp nhận.</summary>
    [HttpPost("bug-reports")]
    [EnableRateLimiting("auth-email")]
    [ProducesResponseType(typeof(MobileBugReportResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MobileBugReportResponse>> CreateBugReport(
        [FromBody] CreateMobileBugReportRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        var report = await _supportService.CreateBugReportAsync(
            userId,
            request,
            cancellationToken);
        return Accepted(report);
    }

    /// <summary>Lấy cuộc trò chuyện mobile đang mở hoặc tạo một cuộc mới.</summary>
    [HttpGet("conversation")]
    [ProducesResponseType(typeof(MobileSupportConversationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MobileSupportConversationResponse>> GetConversation(
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        var conversation = await _supportService.GetOrCreateConversationAsync(
            userId,
            cancellationToken);
        return conversation is null ? NotFound() : Ok(conversation);
    }

    /// <summary>Lấy tin nhắn mới trong cuộc trò chuyện của tài khoản hiện tại.</summary>
    [HttpGet("conversation/{id:int}/messages")]
    [ProducesResponseType(typeof(IReadOnlyList<MobileSupportMessageResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MobileSupportMessageResponse>>> GetMessages(
        int id,
        [FromQuery] int? afterId,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();
        if (id <= 0 || afterId is <= 0)
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Thông tin hội thoại không hợp lệ."
            });

        var messages = await _supportService.GetMessagesAsync(
            userId,
            id,
            afterId,
            cancellationToken);
        return messages is null ? NotFound() : Ok(messages);
    }

    /// <summary>Gửi tin nhắn để nhân viên chăm sóc khách hàng phản hồi.</summary>
    [HttpPost("conversation/{id:int}/messages")]
    [EnableRateLimiting("mobile-support-chat")]
    [ProducesResponseType(typeof(MobileSupportMessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MobileSupportMessageResponse>> SendMessage(
        int id,
        [FromBody] SendMobileSupportMessageRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();
        if (id <= 0)
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Mã hội thoại không hợp lệ."
            });

        var message = await _supportService.SendMessageAsync(
            userId,
            id,
            request.Message,
            cancellationToken);
        return message is null ? NotFound() : Ok(message);
    }

    private string? GetUserId()
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return string.IsNullOrWhiteSpace(userId) ? null : userId;
    }
}
