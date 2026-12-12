import 'package:material_ui/material_ui.dart';

import '../../data/models/mobile_order.dart';
import '../../data/services/order_api_service.dart';

class OrderHistoryPage extends StatefulWidget {
  const OrderHistoryPage({
    required this.accessToken,
    required this.apiService,
    super.key,
  });

  final String accessToken;
  final OrderApiService apiService;

  @override
  State<OrderHistoryPage> createState() => _OrderHistoryPageState();
}

class _OrderHistoryPageState extends State<OrderHistoryPage> {
  late Future<List<MobileOrder>> _ordersFuture;

  @override
  void initState() {
    super.initState();
    _ordersFuture = widget.apiService.getMyOrders(widget.accessToken);
  }

  Future<void> _reload() async {
    final future = widget.apiService.getMyOrders(widget.accessToken);
    setState(() => _ordersFuture = future);
    try {
      await future;
    } on OrderApiException {
      // FutureBuilder displays the failure and leaves the retry option available.
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Lịch sử đơn hàng')),
      body: FutureBuilder<List<MobileOrder>>(
        future: _ordersFuture,
        builder: (context, snapshot) {
          if (snapshot.connectionState != ConnectionState.done) {
            return const Center(child: CircularProgressIndicator());
          }
          if (snapshot.hasError) {
            final error = snapshot.error;
            return _OrdersError(
              message: error is OrderApiException
                  ? error.message
                  : 'Không tải được lịch sử đơn hàng.',
              onRetry: _reload,
            );
          }

          final orders = snapshot.data!;
          if (orders.isEmpty) {
            return RefreshIndicator(
              onRefresh: _reload,
              child: ListView(
                physics: const AlwaysScrollableScrollPhysics(),
                children: const [
                  SizedBox(height: 180),
                  Icon(
                    Icons.receipt_long_outlined,
                    color: Color(0xFF94A3B8),
                    size: 52,
                  ),
                  SizedBox(height: 12),
                  Center(
                    child: Text(
                      'Bạn chưa có đơn hàng nào.',
                      style: TextStyle(color: Color(0xFF64748B)),
                    ),
                  ),
                ],
              ),
            );
          }

          return RefreshIndicator(
            onRefresh: _reload,
            child: ListView.separated(
              physics: const AlwaysScrollableScrollPhysics(),
              padding: const EdgeInsets.all(16),
              itemCount: orders.length,
              separatorBuilder: (_, _) => const SizedBox(height: 10),
              itemBuilder: (context, index) => _OrderCard(order: orders[index]),
            ),
          );
        },
      ),
    );
  }
}

class _OrderCard extends StatelessWidget {
  const _OrderCard({required this.order});

  final MobileOrder order;

  @override
  Widget build(BuildContext context) {
    final statusColor = _statusColor(order.statusCode);
    return Card(
      margin: EdgeInsets.zero,
      child: Padding(
        padding: const EdgeInsets.all(15),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Expanded(
                  child: Text(
                    'Đơn #${order.id.toString().padLeft(5, '0')}',
                    style: const TextStyle(
                      color: Color(0xFF172B4D),
                      fontWeight: FontWeight.w800,
                    ),
                  ),
                ),
                DecoratedBox(
                  decoration: BoxDecoration(
                    color: statusColor.withValues(alpha: 0.1),
                    borderRadius: BorderRadius.circular(30),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(
                      horizontal: 10,
                      vertical: 6,
                    ),
                    child: Text(
                      order.statusLabel,
                      style: TextStyle(
                        color: statusColor,
                        fontSize: 11,
                        fontWeight: FontWeight.w700,
                      ),
                    ),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 5),
            Text(
              _formatDate(order.orderedAt),
              style: const TextStyle(
                color: Color(0xFF64748B),
                fontSize: 12,
              ),
            ),
            const Divider(height: 20),
            ...order.items.map(
              (item) => Padding(
                padding: const EdgeInsets.only(bottom: 6),
                child: Row(
                  children: [
                    const Icon(
                      Icons.menu_book_outlined,
                      color: Color(0xFF1757B8),
                      size: 18,
                    ),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        item.courseTitle,
                        maxLines: 2,
                        overflow: TextOverflow.ellipsis,
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 8),
            Row(
              children: [
                const Expanded(
                  child: Text(
                    'Phương thức',
                    style: TextStyle(color: Color(0xFF64748B), fontSize: 12),
                  ),
                ),
                Text(
                  order.paymentMethod,
                  style: const TextStyle(
                    color: Color(0xFF172B4D),
                    fontSize: 12,
                    fontWeight: FontWeight.w600,
                  ),
                ),
              ],
            ),
            const SizedBox(height: 7),
            Row(
              children: [
                const Expanded(
                  child: Text(
                    'Tổng cộng',
                    style: TextStyle(color: Color(0xFF64748B)),
                  ),
                ),
                Text(
                  _formatPrice(order.totalAmount),
                  style: const TextStyle(
                    color: Color(0xFF1757B8),
                    fontSize: 16,
                    fontWeight: FontWeight.w800,
                  ),
                ),
              ],
            ),
            if (order.note != null && order.note!.isNotEmpty) ...[
              const SizedBox(height: 9),
              Text(
                order.note!,
                style: const TextStyle(
                  color: Color(0xFF64748B),
                  fontSize: 12,
                  height: 1.35,
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }

  static Color _statusColor(String code) => switch (code) {
        'pendingApproval' => const Color(0xFF9A6700),
        'approved' => const Color(0xFF1757B8),
        'paid' => const Color(0xFF168A5B),
        'cancelled' => const Color(0xFFB42318),
        _ => const Color(0xFF64748B),
      };

  static String _formatDate(DateTime date) {
    final local = date.toLocal();
    final day = local.day.toString().padLeft(2, '0');
    final month = local.month.toString().padLeft(2, '0');
    final hour = local.hour.toString().padLeft(2, '0');
    final minute = local.minute.toString().padLeft(2, '0');
    return '$day/$month/${local.year} · $hour:$minute';
  }

  static String _formatPrice(double price) {
    if (price == 0) return 'Miễn phí';
    final amount = price.round().toString();
    final grouped = amount.replaceAllMapped(
      RegExp(r'\B(?=(\d{3})+(?!\d))'),
      (_) => '.',
    );
    return '$grouped đ';
  }
}

class _OrdersError extends StatelessWidget {
  const _OrdersError({required this.message, required this.onRetry});

  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(28),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            const Icon(
              Icons.cloud_off_rounded,
              color: Color(0xFF64748B),
              size: 48,
            ),
            const SizedBox(height: 12),
            Text(message, textAlign: TextAlign.center),
            const SizedBox(height: 16),
            FilledButton(onPressed: onRetry, child: const Text('Thử lại')),
          ],
        ),
      ),
    );
  }
}
