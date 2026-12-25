import 'dart:async';

import 'package:material_ui/material_ui.dart';

import '../../data/support_api_service.dart';

class SupportChatPage extends StatefulWidget {
  const SupportChatPage({
    required this.accessToken,
    required this.apiService,
    super.key,
  });

  final String accessToken;
  final SupportApiService apiService;

  @override
  State<SupportChatPage> createState() => _SupportChatPageState();
}

class _SupportChatPageState extends State<SupportChatPage> {
  final _messageController = TextEditingController();
  final _scrollController = ScrollController();
  MobileSupportConversation? _conversation;
  List<MobileSupportMessage> _messages = [];
  Timer? _pollTimer;
  bool _isLoading = false;
  bool _isSending = false;
  bool _isPolling = false;
  String? _errorMessage;

  @override
  void initState() {
    super.initState();
    _loadConversation();
  }

  @override
  void dispose() {
    _pollTimer?.cancel();
    _messageController.dispose();
    _scrollController.dispose();
    super.dispose();
  }

  Future<void> _loadConversation() async {
    if (_isLoading) return;
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });
    try {
      final conversation = await widget.apiService.getConversation(
        widget.accessToken,
      );
      if (!mounted) return;
      setState(() {
        _conversation = conversation;
        _messages = conversation.messages;
        _isLoading = false;
      });
      _startPolling();
      _scrollToLatest();
    } on SupportApiException catch (error) {
      if (!mounted) return;
      setState(() {
        _errorMessage = error.message;
        _isLoading = false;
      });
    }
  }

  void _startPolling() {
    _pollTimer?.cancel();
    _pollTimer = Timer.periodic(
      const Duration(seconds: 4),
      (_) => _pollMessages(),
    );
  }

  Future<void> _pollMessages() async {
    final conversation = _conversation;
    if (_isPolling || conversation == null) return;
    _isPolling = true;
    try {
      final newMessages = await widget.apiService.getNewMessages(
        accessToken: widget.accessToken,
        conversationId: conversation.id,
        afterId: _messages.isEmpty ? null : _messages.last.id,
      );
      if (!mounted) return;
      if (newMessages.isEmpty) {
        if (_errorMessage != null) {
          setState(() => _errorMessage = null);
        }
        return;
      }
      setState(() {
        _mergeMessages(newMessages);
        _errorMessage = null;
      });
      _scrollToLatest();
    } on SupportApiException catch (error) {
      if (mounted) setState(() => _errorMessage = error.message);
    } finally {
      _isPolling = false;
    }
  }

  Future<void> _sendMessage() async {
    final conversation = _conversation;
    final message = _messageController.text.trim();
    if (_isSending || conversation == null || message.isEmpty) return;
    setState(() {
      _isSending = true;
      _errorMessage = null;
    });
    try {
      final sentMessage = await widget.apiService.sendMessage(
        accessToken: widget.accessToken,
        conversationId: conversation.id,
        message: message,
      );
      if (!mounted) return;
      _messageController.clear();
      setState(() {
        _mergeMessages([sentMessage]);
      });
      _scrollToLatest();
    } on SupportApiException catch (error) {
      if (mounted) setState(() => _errorMessage = error.message);
    } finally {
      if (mounted) setState(() => _isSending = false);
    }
  }

  void _scrollToLatest() {
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!_scrollController.hasClients) return;
      _scrollController.animateTo(
        _scrollController.position.maxScrollExtent,
        duration: const Duration(milliseconds: 220),
        curve: Curves.easeOut,
      );
    });
  }

  void _mergeMessages(List<MobileSupportMessage> incoming) {
    final byId = <int, MobileSupportMessage>{
      for (final message in _messages) message.id: message,
      for (final message in incoming) message.id: message,
    };
    _messages = byId.values.toList()
      ..sort((left, right) => left.id.compareTo(right.id));
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Chat với CSKH')),
      body: _isLoading
          ? const Center(child: CircularProgressIndicator())
          : _conversation == null
          ? _ChatLoadError(
              message: _errorMessage ?? 'Chưa tải được hội thoại.',
              onRetry: _loadConversation,
            )
          : Column(
              children: [
                const Padding(
                  padding: EdgeInsets.fromLTRB(16, 10, 16, 8),
                  child: Text(
                    'Tin nhắn được gửi đến đội ngũ CSKH. Nhân viên sẽ phản hồi tại đây.',
                    style: TextStyle(color: Color(0xFF64748B), fontSize: 12),
                    textAlign: TextAlign.center,
                  ),
                ),
                Expanded(
                  child: _messages.isEmpty
                      ? const Center(
                          child: Text(
                            'Bạn cần hỗ trợ gì? Hãy gửi tin nhắn cho CSKH.',
                            textAlign: TextAlign.center,
                            style: TextStyle(color: Color(0xFF64748B)),
                          ),
                        )
                      : ListView.builder(
                          controller: _scrollController,
                          padding: const EdgeInsets.all(16),
                          itemCount: _messages.length,
                          itemBuilder: (context, index) {
                            final message = _messages[index];
                            final isCustomer = message.senderRole == 'customer';
                            return Align(
                              alignment: isCustomer
                                  ? Alignment.centerRight
                                  : Alignment.centerLeft,
                              child: Container(
                                constraints: BoxConstraints(
                                  maxWidth:
                                      MediaQuery.sizeOf(context).width * 0.78,
                                ),
                                margin: const EdgeInsets.only(bottom: 10),
                                padding: const EdgeInsets.symmetric(
                                  horizontal: 14,
                                  vertical: 10,
                                ),
                                decoration: BoxDecoration(
                                  color: isCustomer
                                      ? const Color(0xFF1757B8)
                                      : const Color(0xFFEAF1FF),
                                  borderRadius: BorderRadius.circular(16),
                                ),
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Text(
                                      isCustomer
                                          ? 'Bạn'
                                          : message.senderRole == 'ai'
                                          ? 'Trợ lý'
                                          : 'CSKH',
                                      style: TextStyle(
                                        color: isCustomer
                                            ? Colors.white70
                                            : const Color(0xFF64748B),
                                        fontSize: 11,
                                        fontWeight: FontWeight.w700,
                                      ),
                                    ),
                                    const SizedBox(height: 3),
                                    Text(
                                      message.content,
                                      style: TextStyle(
                                        color: isCustomer
                                            ? Colors.white
                                            : const Color(0xFF172B4D),
                                      ),
                                    ),
                                    const SizedBox(height: 4),
                                    Text(
                                      _formatTime(message.sentAt),
                                      style: TextStyle(
                                        color: isCustomer
                                            ? Colors.white70
                                            : const Color(0xFF64748B),
                                        fontSize: 10,
                                      ),
                                    ),
                                  ],
                                ),
                              ),
                            );
                          },
                        ),
                ),
                if (_errorMessage != null)
                  Padding(
                    padding: const EdgeInsets.symmetric(horizontal: 14),
                    child: Text(
                      _errorMessage!,
                      style: const TextStyle(color: Color(0xFFB42318)),
                    ),
                  ),
                SafeArea(
                  top: false,
                  child: Padding(
                    padding: const EdgeInsets.fromLTRB(12, 8, 12, 10),
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.end,
                      children: [
                        Expanded(
                          child: TextField(
                            controller: _messageController,
                            minLines: 1,
                            maxLines: 4,
                            maxLength: 2000,
                            decoration: const InputDecoration(
                              hintText: 'Nhập tin nhắn...',
                              border: OutlineInputBorder(),
                              counterText: '',
                            ),
                            onSubmitted: (_) => _sendMessage(),
                          ),
                        ),
                        const SizedBox(width: 8),
                        IconButton.filled(
                          onPressed: _isSending ? null : _sendMessage,
                          icon: _isSending
                              ? const SizedBox(
                                  width: 18,
                                  height: 18,
                                  child: CircularProgressIndicator(
                                    strokeWidth: 2,
                                  ),
                                )
                              : const Icon(Icons.send_rounded),
                          tooltip: 'Gửi tin nhắn',
                        ),
                      ],
                    ),
                  ),
                ),
              ],
            ),
    );
  }

  static String _formatTime(DateTime time) {
    final local = time.toLocal();
    final hour = local.hour.toString().padLeft(2, '0');
    final minute = local.minute.toString().padLeft(2, '0');
    return '$hour:$minute';
  }
}

class _ChatLoadError extends StatelessWidget {
  const _ChatLoadError({required this.message, required this.onRetry});

  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(message, textAlign: TextAlign.center),
            const SizedBox(height: 12),
            FilledButton.icon(
              onPressed: onRetry,
              icon: const Icon(Icons.refresh_rounded),
              label: const Text('Thử lại'),
            ),
          ],
        ),
      ),
    );
  }
}
