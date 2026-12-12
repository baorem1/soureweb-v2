namespace WebKhoaHoc.Models.Api;

/// <summary>Thông tin đơn hàng khóa học của tài khoản mobile.</summary>
/// <param name="Id">Mã đơn hàng.</param>
/// <param name="OrderedAt">Thời điểm tạo đơn.</param>
/// <param name="TotalAmount">Tổng tiền tại thời điểm tạo đơn.</param>
/// <param name="StatusCode">Mã trạng thái ổn định.</param>
/// <param name="StatusLabel">Trạng thái hiển thị.</param>
/// <param name="PaymentMethod">Phương thức thanh toán đã chọn.</param>
/// <param name="Note">Ghi chú đơn hàng.</param>
/// <param name="Items">Các khóa học trong đơn.</param>
public sealed record MobileOrderResponse(
    int Id,
    DateTimeOffset OrderedAt,
    decimal TotalAmount,
    string StatusCode,
    string StatusLabel,
    string PaymentMethod,
    string? Note,
    IReadOnlyList<MobileOrderItemResponse> Items);

/// <summary>Một khóa học trong đơn hàng mobile.</summary>
/// <param name="CourseId">Mã khóa học.</param>
/// <param name="CourseTitle">Tên khóa học tại thời điểm trả dữ liệu.</param>
/// <param name="UnitPrice">Đơn giá trong đơn hàng.</param>
public sealed record MobileOrderItemResponse(
    int CourseId,
    string CourseTitle,
    decimal UnitPrice);

/// <summary>Kết quả tạo liên kết thanh toán PayOS cho mobile.</summary>
public sealed record MobilePaymentCreationResponse(
    int OrderId,
    decimal Amount,
    string CheckoutUrl,
    string StatusCode,
    string StatusLabel);
