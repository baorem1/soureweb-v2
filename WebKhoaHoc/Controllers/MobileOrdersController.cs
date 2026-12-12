using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebKhoaHoc.Models.Api;
using WebKhoaHoc.Services;

namespace WebKhoaHoc.Controllers;

/// <summary>Đơn đặt khóa học và thanh toán thử nghiệm trên mobile.</summary>
[ApiController]
[Route("api/mobile/orders")]
[Authorize(AuthenticationSchemes = MobileAuthDefaults.BearerScheme)]
public sealed class MobileOrdersController : ControllerBase
{
    private readonly IMobileOrderService _orderService;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public MobileOrdersController(
        IMobileOrderService orderService,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _orderService = orderService;
        _configuration = configuration;
        _environment = environment;
    }

    /// <summary>Lấy lịch sử đơn hàng của tài khoản hiện tại.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MobileOrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MobileOrderResponse>>> GetOrders(
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        var orders = await _orderService.GetOrdersAsync(userId, cancellationToken);
        return Ok(orders);
    }

    /// <summary>Lấy chi tiết một đơn thuộc tài khoản hiện tại.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MobileOrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MobileOrderResponse>> GetOrderById(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();
        if (id <= 0)
            return BadRequest(new ProblemDetails { Title = "Mã đơn hàng không hợp lệ." });

        var order = await _orderService.GetOrderAsync(userId, id, cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    /// <summary>Tạo đơn thử nghiệm chờ admin duyệt, không thu tiền qua cổng thanh toán.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(MobileOrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MobileOrderResponse>> CreateOrder(
        CreateMobileOrderRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        var result = await _orderService.CreatePendingOrderAsync(
            userId,
            request.CourseId,
            cancellationToken);

        return result.Status switch
        {
            MobileOrderCreationStatus.Created when result.Order is not null =>
                CreatedAtAction(
                    nameof(GetOrderById),
                    new { id = result.Order.Id },
                    result.Order),
            MobileOrderCreationStatus.UserNotFound => NotFound(new ProblemDetails
            {
                Title = "Không tìm thấy tài khoản."
            }),
            MobileOrderCreationStatus.CourseNotFound => NotFound(new ProblemDetails
            {
                Title = "Không tìm thấy khóa học đang mở."
            }),
            MobileOrderCreationStatus.AlreadyEnrolled => Conflict(new ProblemDetails
            {
                Title = "Bạn đã sở hữu khóa học này."
            }),
            MobileOrderCreationStatus.PendingOrderExists => Conflict(new ProblemDetails
            {
                Title = "Bạn đã có đơn chờ duyệt cho khóa học này."
            }),
            _ => throw new InvalidOperationException("Kết quả tạo đơn không hợp lệ.")
        };
    }

    /// <summary>Tạo đơn thanh toán thật và liên kết checkout PayOS.</summary>
    [HttpPost("payos")]
    [ProducesResponseType(typeof(MobilePaymentCreationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<MobilePaymentCreationResponse>> CreatePayOSPayment(
        CreateMobileOrderRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        string? returnBaseUrl;
        var configuredUrl = _configuration["PayOS:BaseUrl"];
        if (Uri.TryCreate(configuredUrl, UriKind.Absolute, out var configuredUri) &&
            configuredUri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            returnBaseUrl = configuredUri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        }
        else
        {
            var requestUrl = $"{Request.Scheme}://{Request.Host}";
            if (!Uri.TryCreate(requestUrl, UriKind.Absolute, out var requestUri) ||
                !requestUri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = "PayOS chưa được cấu hình.",
                    Detail = "Cần cấu hình PayOS:BaseUrl bằng URL HTTPS công khai."
                });
            }
            returnBaseUrl = requestUri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        }

        var result = await _orderService.CreatePayOSPaymentAsync(
            userId,
            request.CourseId,
            returnBaseUrl,
            cancellationToken);

        return result.Status switch
        {
            MobilePaymentCreationStatus.Created when result.Payment is not null =>
                StatusCode(StatusCodes.Status201Created, result.Payment),
            MobilePaymentCreationStatus.UserNotFound => NotFound(new ProblemDetails
            {
                Title = "Không tìm thấy tài khoản."
            }),
            MobilePaymentCreationStatus.CourseNotFound => NotFound(new ProblemDetails
            {
                Title = "Không tìm thấy khóa học đang mở."
            }),
            MobilePaymentCreationStatus.AlreadyEnrolled => Conflict(new ProblemDetails
            {
                Title = "Bạn đã sở hữu khóa học này."
            }),
            MobilePaymentCreationStatus.PendingOrderExists => Conflict(new ProblemDetails
            {
                Title = "Bạn đã có đơn thanh toán đang chờ PayOS."
            }),
            MobilePaymentCreationStatus.FreeCourse => BadRequest(new ProblemDetails
            {
                Title = "Khóa học miễn phí không cần thanh toán."
            }),
            MobilePaymentCreationStatus.PayOSConfigurationError =>
                StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = "PayOS chưa được cấu hình.",
                    Detail = "Thiếu ClientId, ApiKey hoặc ChecksumKey."
                }),
            MobilePaymentCreationStatus.PayOSLinkError =>
                StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
                {
                    Status = StatusCodes.Status502BadGateway,
                    Title = "Không tạo được liên kết PayOS.",
                    Detail = "Vui lòng thử lại sau."
                }),
            _ => throw new InvalidOperationException("Kết quả tạo thanh toán không hợp lệ.")
        };
    }

    private string? GetUserId() =>
        User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
}
