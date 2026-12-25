import 'package:material_ui/material_ui.dart';

import 'dart:async';

import 'package:url_launcher/url_launcher.dart';

import '../../../courses/data/models/mobile_course.dart';
import '../../../courses/presentation/pages/course_learning_page.dart';
import '../../data/models/mobile_order.dart';
import '../../data/models/mobile_payment.dart';
import '../../data/services/order_api_service.dart';
import 'order_history_page.dart';

class CourseCheckoutPage extends StatefulWidget {
  const CourseCheckoutPage({
    required this.course,
    required this.accessToken,
    required this.orderApiService,
    super.key,
  });

  final MobileCourse course;
  final String accessToken;
  final OrderApiService orderApiService;

  @override
  State<CourseCheckoutPage> createState() => _CourseCheckoutPageState();
}

class _CourseCheckoutPageState extends State<CourseCheckoutPage> {
  bool _isSubmitting = false;
  String? _errorMessage;
  MobileOrder? _createdOrder;
  MobilePayment? _payment;
  Timer? _statusTimer;

  @override
  void dispose() {
    _statusTimer?.cancel();
    super.dispose();
  }

  Future<void> _createPayment() async {
    if (_isSubmitting || _payment != null) return;
    setState(() {
      _isSubmitting = true;
      _errorMessage = null;
    });

    try {
      if (widget.course.isFree) {
        final order = await widget.orderApiService.createPendingOrder(
          accessToken: widget.accessToken,
          courseId: widget.course.id,
        );
        if (!mounted) return;
        setState(() => _createdOrder = order);
        return;
      }

      final payment = await widget.orderApiService.createPayOSPayment(
        accessToken: widget.accessToken,
        courseId: widget.course.id,
      );
      if (!mounted) return;
      setState(() => _payment = payment);
      final uri = Uri.tryParse(payment.checkoutUrl);
      if (uri != null) {
        await launchUrl(uri, mode: LaunchMode.externalApplication);
      }
      _startStatusPolling(payment.orderId);
    } on OrderApiException catch (error) {
      if (mounted) setState(() => _errorMessage = error.message);
    } finally {
      if (mounted) setState(() => _isSubmitting = false);
    }
  }

  void _startStatusPolling(int orderId) {
    _statusTimer?.cancel();
    _statusTimer = Timer.periodic(const Duration(seconds: 3), (_) async {
      try {
        final order = await widget.orderApiService.getOrder(
          widget.accessToken,
          orderId,
        );
        if (!mounted) return;
        if (order.statusCode == 'paid' || order.statusCode == 'approved') {
          _statusTimer?.cancel();
          setState(() => _createdOrder = order);
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(
              content: Text('Thanh toán thành công. Đã cấp quyền học.'),
            ),
          );
        }
      } on OrderApiException {
        // Tiếp tục polling nếu PayOS/webhook chưa cập nhật.
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    final order = _createdOrder;
    final payment = _payment;
    return Scaffold(
      appBar: AppBar(title: const Text('Thanh toán khóa học')),
      body: ListView(
        padding: const EdgeInsets.all(18),
        children: [
          Card(
            margin: EdgeInsets.zero,
            child: Padding(
              padding: const EdgeInsets.all(18),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text(
                    'Thông tin khóa học',
                    style: TextStyle(
                      color: Color(0xFF172B4D),
                      fontSize: 17,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                  const SizedBox(height: 12),
                  Text(
                    widget.course.title,
                    style: const TextStyle(
                      color: Color(0xFF172B4D),
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                  const SizedBox(height: 12),
                  const Divider(height: 1),
                  const SizedBox(height: 12),
                  _CheckoutRow(
                    label: widget.course.isFree ? 'Chi phí' : 'Tạm tính',
                    value: widget.course.isFree
                        ? 'Miễn phí'
                        : _formatPrice(widget.course.price),
                  ),
                  const SizedBox(height: 8),
                  _CheckoutRow(
                    label: 'Phương thức',
                    value: widget.course.isFree
                        ? 'Đăng ký miễn phí'
                        : 'VietQR (PayOS)',
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: const Color(0xFFFFF6E5),
              borderRadius: BorderRadius.circular(14),
              border: Border.all(color: const Color(0xFFFFD98A)),
            ),
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Icon(
                  Icons.info_outline_rounded,
                  color: Color(0xFF9A6700),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: Text(
                    widget.course.isFree
                        ? 'Khóa học miễn phí: đăng ký xong là có thể học ngay, không cần admin duyệt.'
                        : 'Bạn sẽ được chuyển sang cổng PayOS để quét mã VietQR và thanh toán. Không cấp quyền học cho đến khi hệ thống xác nhận đã nhận tiền.',
                    style: const TextStyle(
                      color: Color(0xFF795300),
                      height: 1.4,
                    ),
                  ),
                ),
              ],
            ),
          ),
          if (_errorMessage != null) ...[
            const SizedBox(height: 14),
            Text(
              _errorMessage!,
              style: const TextStyle(color: Color(0xFFB42318)),
            ),
          ],
          const SizedBox(height: 22),
          if (order == null && payment == null)
            FilledButton.icon(
              onPressed: _isSubmitting ? null : _createPayment,
              icon: _isSubmitting
                  ? const SizedBox(
                      width: 18,
                      height: 18,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    )
                  : const Icon(Icons.receipt_long_rounded),
              label: Text(
                _isSubmitting
                    ? 'Đang tạo đơn...'
                    : widget.course.isFree
                    ? 'Đăng ký miễn phí'
                    : 'Thanh toán bằng PayOS',
              ),
            )
          else if (order == null && payment != null) ...[
            Card(
              margin: EdgeInsets.zero,
              color: const Color(0xFFFFF6E5),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  children: [
                    const Icon(
                      Icons.qr_code_2_rounded,
                      color: Color(0xFF1757B8),
                      size: 42,
                    ),
                    const SizedBox(height: 8),
                    Text(
                      'Đơn #${payment.orderId.toString().padLeft(5, '0')}',
                      style: const TextStyle(
                        color: Color(0xFF172B4D),
                        fontWeight: FontWeight.w800,
                        fontSize: 16,
                      ),
                    ),
                    const SizedBox(height: 6),
                    const Text(
                      'Đang chờ PayOS xác nhận thanh toán...',
                      textAlign: TextAlign.center,
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),
            OutlinedButton.icon(
              onPressed: () async {
                final uri = Uri.tryParse(payment.checkoutUrl);
                if (uri != null) {
                  await launchUrl(uri, mode: LaunchMode.externalApplication);
                }
              },
              icon: const Icon(Icons.open_in_new_rounded),
              label: const Text('Mở lại trang PayOS'),
            ),
          ] else ...[
            Card(
              margin: EdgeInsets.zero,
              color: const Color(0xFFEAF7EF),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  children: [
                    const Icon(
                      Icons.check_circle_rounded,
                      color: Color(0xFF168A5B),
                      size: 42,
                    ),
                    const SizedBox(height: 8),
                    Text(
                      widget.course.isFree
                          ? 'Đăng ký thành công!'
                          : 'Đã tạo đơn #${order!.id.toString().padLeft(5, '0')}',
                      style: const TextStyle(
                        color: Color(0xFF14532D),
                        fontSize: 17,
                        fontWeight: FontWeight.w700,
                      ),
                      textAlign: TextAlign.center,
                    ),
                    const SizedBox(height: 6),
                    Text(
                      order!.statusLabel,
                      style: const TextStyle(color: Color(0xFF166534)),
                    ),
                    const SizedBox(height: 6),
                    Text(
                      widget.course.isFree
                          ? 'Bạn đã có quyền truy cập khóa học ngay.'
                          : 'Thanh toán đã được xác nhận. Bạn có thể xem trạng thái và bắt đầu học tại Lịch sử đơn hàng.',
                      textAlign: TextAlign.center,
                      style: TextStyle(color: Color(0xFF166534)),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),
            if (widget.course.isFree)
              FilledButton.icon(
                onPressed: () => Navigator.of(context).push(
                  MaterialPageRoute<void>(
                    builder: (_) => CourseLearningPage(
                      courseId: widget.course.id,
                      courseTitle: widget.course.title,
                      accessToken: widget.accessToken,
                    ),
                  ),
                ),
                icon: const Icon(Icons.play_arrow_rounded),
                label: const Text('Bắt đầu học'),
              )
            else
              OutlinedButton(
                onPressed: () => Navigator.of(context).push(
                  MaterialPageRoute<void>(
                    builder: (_) => OrderHistoryPage(
                      accessToken: widget.accessToken,
                      apiService: widget.orderApiService,
                    ),
                  ),
                ),
                child: const Text('Xem lịch sử đơn hàng'),
              ),
          ],
        ],
      ),
    );
  }

  static String _formatPrice(double price) {
    final amount = price.round().toString();
    final grouped = amount.replaceAllMapped(
      RegExp(r'\B(?=(\d{3})+(?!\d))'),
      (_) => '.',
    );
    return '$grouped đ';
  }
}

class _CheckoutRow extends StatelessWidget {
  const _CheckoutRow({required this.label, required this.value});

  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        Expanded(
          child: Text(label, style: const TextStyle(color: Color(0xFF64748B))),
        ),
        Text(value, style: const TextStyle(fontWeight: FontWeight.w700)),
      ],
    );
  }
}
