import 'package:material_ui/material_ui.dart';

import '../../data/support_api_service.dart';

class BugReportPage extends StatefulWidget {
  const BugReportPage({
    required this.accessToken,
    required this.apiService,
    super.key,
  });

  final String accessToken;
  final SupportApiService apiService;

  @override
  State<BugReportPage> createState() => _BugReportPageState();
}

class _BugReportPageState extends State<BugReportPage> {
  final _formKey = GlobalKey<FormState>();
  final _descriptionController = TextEditingController();
  String _category = 'Lỗi kỹ thuật';
  bool _isSubmitting = false;
  String? _errorMessage;

  @override
  void dispose() {
    _descriptionController.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (_isSubmitting || !_formKey.currentState!.validate()) return;
    setState(() {
      _isSubmitting = true;
      _errorMessage = null;
    });

    try {
      final report = await widget.apiService.createBugReport(
        accessToken: widget.accessToken,
        category: _category,
        description: _descriptionController.text.trim(),
      );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Đã gửi báo cáo #${report.id}. ${report.statusLabel}.'),
        ),
      );
      Navigator.of(context).pop();
    } on SupportApiException catch (error) {
      if (mounted) setState(() => _errorMessage = error.message);
    } finally {
      if (mounted) setState(() => _isSubmitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Báo lỗi / Góp ý')),
      body: Form(
        key: _formKey,
        child: ListView(
          padding: const EdgeInsets.all(20),
          children: [
            const Text(
              'Gửi vấn đề bạn gặp để đội ngũ hỗ trợ kiểm tra.',
              style: TextStyle(color: Color(0xFF64748B)),
            ),
            const SizedBox(height: 18),
            DropdownButtonFormField<String>(
              initialValue: _category,
              decoration: const InputDecoration(
                labelText: 'Loại vấn đề',
                border: OutlineInputBorder(),
              ),
              items: const [
                DropdownMenuItem(
                  value: 'Lỗi kỹ thuật',
                  child: Text('Lỗi kỹ thuật'),
                ),
                DropdownMenuItem(value: 'Tài khoản', child: Text('Tài khoản')),
                DropdownMenuItem(value: 'Khóa học', child: Text('Khóa học')),
                DropdownMenuItem(
                  value: 'Thanh toán',
                  child: Text('Thanh toán'),
                ),
                DropdownMenuItem(value: 'Góp ý', child: Text('Góp ý')),
              ],
              onChanged: _isSubmitting
                  ? null
                  : (value) {
                      if (value != null) setState(() => _category = value);
                    },
            ),
            const SizedBox(height: 14),
            TextFormField(
              controller: _descriptionController,
              enabled: !_isSubmitting,
              minLines: 5,
              maxLines: 8,
              maxLength: 2000,
              decoration: const InputDecoration(
                labelText: 'Mô tả chi tiết',
                hintText: 'Mô tả các bước gây lỗi và kết quả bạn mong đợi.',
                alignLabelWithHint: true,
                border: OutlineInputBorder(),
              ),
              validator: (value) {
                final text = value?.trim() ?? '';
                if (text.length < 10) {
                  return 'Mô tả cần tối thiểu 10 ký tự.';
                }
                return null;
              },
            ),
            if (_errorMessage != null) ...[
              const SizedBox(height: 8),
              Text(
                _errorMessage!,
                style: const TextStyle(color: Color(0xFFB42318)),
              ),
            ],
            const SizedBox(height: 16),
            FilledButton.icon(
              onPressed: _isSubmitting ? null : _submit,
              icon: _isSubmitting
                  ? const SizedBox(
                      width: 18,
                      height: 18,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    )
                  : const Icon(Icons.send_rounded),
              label: Text(_isSubmitting ? 'Đang gửi...' : 'Gửi báo cáo'),
            ),
          ],
        ),
      ),
    );
  }
}
