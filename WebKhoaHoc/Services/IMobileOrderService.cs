using WebKhoaHoc.Models.Api;

namespace WebKhoaHoc.Services;

public interface IMobileOrderService
{
    Task<MobilePaymentCreationResult> CreatePayOSPaymentAsync(
        string userId,
        int courseId,
        string returnBaseUrl,
        CancellationToken cancellationToken);

    Task<MobileOrderCreationResult> CreatePendingOrderAsync(
        string userId,
        int courseId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MobileOrderResponse>> GetOrdersAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<MobileOrderResponse?> GetOrderAsync(
        string userId,
        int orderId,
        CancellationToken cancellationToken);
}

public enum MobileOrderCreationStatus
{
    Created,
    UserNotFound,
    CourseNotFound,
    AlreadyEnrolled,
    PendingOrderExists
}

public sealed record MobileOrderCreationResult(
    MobileOrderCreationStatus Status,
    MobileOrderResponse? Order);

public enum MobilePaymentCreationStatus
{
    Created,
    UserNotFound,
    CourseNotFound,
    AlreadyEnrolled,
    PendingOrderExists,
    FreeCourse,
    PayOSConfigurationError,
    PayOSLinkError
}

public sealed record MobilePaymentCreationResult(
    MobilePaymentCreationStatus Status,
    MobilePaymentCreationResponse? Payment);
