import 'package:material_ui/material_ui.dart';
import 'package:url_launcher/url_launcher.dart';
import 'package:flutter/services.dart';

import '../../data/services/course_api_service.dart';
import '../../../../core/config/app_config.dart';

class CertificatePage extends StatefulWidget {
  const CertificatePage({
    required this.accessToken,
    this.apiService,
    super.key,
  });

  final String accessToken;
  final CourseApiService? apiService;

  @override
  State<CertificatePage> createState() => _CertificatePageState();
}

class _CertificatePageState extends State<CertificatePage> {
  late final CourseApiService _apiService;
  late final bool _ownsApiService;
  late Future<List<Map<String, dynamic>>> _future;

  @override
  void initState() {
    super.initState();
    _apiService = widget.apiService ?? CourseApiService();
    _ownsApiService = widget.apiService == null;
    _reload();
  }

  @override
  void dispose() {
    if (_ownsApiService) _apiService.close();
    super.dispose();
  }

  void _reload() {
    _future = _apiService.getCertificates(accessToken: widget.accessToken);
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Chứng nhận của tôi')),
      body: FutureBuilder<List<Map<String, dynamic>>>(
        future: _future,
        builder: (context, snapshot) {
          if (snapshot.connectionState != ConnectionState.done) {
            return const Center(child: CircularProgressIndicator());
          }
          if (snapshot.hasError) {
            final error = snapshot.error;
            final message = error is CourseApiException
                ? error.message
                : 'Không tải được chứng nhận.';
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Text(message, textAlign: TextAlign.center),
                    const SizedBox(height: 12),
                    FilledButton(
                      onPressed: () => setState(_reload),
                      child: const Text('Thử lại'),
                    ),
                  ],
                ),
              ),
            );
          }
          final certificates = snapshot.data!;
          if (certificates.isEmpty) {
            return const Center(
              child: Padding(
                padding: EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      Icons.workspace_premium_outlined,
                      size: 56,
                      color: Color(0xFF94A3B8),
                    ),
                    SizedBox(height: 12),
                    Text(
                      'Hoàn thành 100% khóa học để nhận chứng nhận.',
                      textAlign: TextAlign.center,
                    ),
                  ],
                ),
              ),
            );
          }
          return ListView.separated(
            padding: const EdgeInsets.all(16),
            itemCount: certificates.length,
            separatorBuilder: (_, _) => const SizedBox(height: 12),
            itemBuilder: (context, index) {
              final certificate = certificates[index];
              final revoked = certificate['status'] == 'revoked';
              return Card(
                clipBehavior: Clip.antiAlias,
                child: Padding(
                  padding: const EdgeInsets.all(18),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Icon(
                            revoked
                                ? Icons.cancel_outlined
                                : Icons.workspace_premium_rounded,
                            color: revoked
                                ? const Color(0xFFDC3545)
                                : const Color(0xFFE7A819),
                            size: 34,
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: Text(
                              revoked
                                  ? 'Chứng nhận đã thu hồi'
                                  : 'Chứng nhận hoàn thành',
                              style: const TextStyle(
                                fontSize: 17,
                                fontWeight: FontWeight.w800,
                              ),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 14),
                      Text(
                        certificate['courseTitle'] as String,
                        style: const TextStyle(
                          color: Color(0xFF172B4D),
                          fontSize: 16,
                          fontWeight: FontWeight.w700,
                        ),
                      ),
                      const SizedBox(height: 6),
                      Text(
                        'Học viên: ${certificate['studentName']}',
                        style: const TextStyle(color: Color(0xFF64748B)),
                      ),
                      const SizedBox(height: 12),
                      const Divider(),
                      const SizedBox(height: 8),
                      Text(
                        'Mã chứng nhận',
                        style: TextStyle(
                          color: Colors.grey.shade600,
                          fontSize: 12,
                        ),
                      ),
                      const SizedBox(height: 4),
                      SelectableText(
                        certificate['code'] as String,
                        style: const TextStyle(
                          color: Color(0xFF1757B8),
                          fontWeight: FontWeight.w800,
                        ),
                      ),
                      if (revoked &&
                          (certificate['revocationReason'] as String?)
                                  ?.isNotEmpty ==
                              true)
                        Padding(
                          padding: const EdgeInsets.only(top: 10),
                          child: Text(
                            'Lý do: ${certificate['revocationReason']}',
                            style: const TextStyle(color: Color(0xFFDC3545)),
                          ),
                        ),
                      const SizedBox(height: 14),
                      SizedBox(
                        width: double.infinity,
                        child: OutlinedButton.icon(
                          onPressed: () {
                            Navigator.of(context).push(
                              MaterialPageRoute<void>(
                                builder: (_) => CertificateDetailPage(
                                  certificate: certificate,
                                ),
                              ),
                            );
                          },
                          icon: const Icon(Icons.visibility_outlined),
                          label: const Text('Xem mẫu chứng nhận'),
                        ),
                      ),
                    ],
                  ),
                ),
              );
            },
          );
        },
      ),
    );
  }
}

class CertificateDetailPage extends StatelessWidget {
  const CertificateDetailPage({required this.certificate, super.key});

  final Map<String, dynamic> certificate;

  String _formatDate(Object? value) {
    if (value is! String) return '--/--/----';
    final date = DateTime.tryParse(value);
    if (date == null) return value;
    return '${date.day.toString().padLeft(2, '0')}/'
        '${date.month.toString().padLeft(2, '0')}/'
        '${date.year}';
  }

  Future<void> _verifyCertificate(BuildContext context) async {
    final code = certificate['code'] as String;
    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null) return;
    await launchUrl(
      baseUri.resolve('/ChungChi/XacThuc?ma=${Uri.encodeComponent(code)}'),
      mode: LaunchMode.externalApplication,
    );
  }

  @override
  Widget build(BuildContext context) {
    final revoked = certificate['status'] == 'revoked';
    final courseTitle = certificate['courseTitle'] as String;
    final studentName = certificate['studentName'] as String;
    final code = certificate['code'] as String;
    final completedAt = _formatDate(certificate['completedAt']);

    return Scaffold(
      backgroundColor: const Color(0xFFE9EDF3),
      appBar: AppBar(
        title: const Text('Chứng nhận hoàn thành'),
        actions: [
          IconButton(
            tooltip: 'Xoay ngang',
            onPressed: () async {
              final orientation = MediaQuery.orientationOf(context);
              if (orientation == Orientation.portrait) {
                await SystemChrome.setPreferredOrientations([
                  DeviceOrientation.landscapeLeft,
                  DeviceOrientation.landscapeRight,
                ]);
              } else {
                await SystemChrome.setPreferredOrientations([
                  DeviceOrientation.portraitUp,
                  DeviceOrientation.portraitDown,
                ]);
              }
            },
            icon: const Icon(Icons.screen_rotation_outlined),
          ),
          IconButton(
            tooltip: 'Tra cứu xác thực',
            onPressed: () => _verifyCertificate(context),
            icon: const Icon(Icons.verified_outlined),
          ),
        ],
      ),
      body: Center(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(14),
          child: AspectRatio(
            aspectRatio: 297 / 210,
            child: Container(
              decoration: BoxDecoration(
                color: const Color(0xFFFFFDF7),
                border: Border.all(color: const Color(0xFFA77C2A), width: 5),
                borderRadius: BorderRadius.circular(4),
                boxShadow: const [
                  BoxShadow(
                    color: Color(0x22000000),
                    blurRadius: 12,
                    offset: Offset(0, 6),
                  ),
                ],
              ),
              child: Stack(
                fit: StackFit.expand,
                children: [
                  Container(
                    margin: const EdgeInsets.all(8),
                    decoration: BoxDecoration(
                      border: Border.all(
                        color: const Color(0xFFD9BD7A),
                        width: 1,
                      ),
                    ),
                  ),
                  Positioned(
                    top: 4,
                    left: 4,
                    child: Container(
                      width: 18,
                      height: 18,
                      color: const Color(0xFFFFFDF7),
                      child: Container(
                        margin: const EdgeInsets.all(3),
                        decoration: BoxDecoration(
                          border: Border.all(
                            color: const Color(0xFFA77C2A),
                            width: 1,
                          ),
                        ),
                      ),
                    ),
                  ),
                  Positioned(
                    top: 4,
                    right: 4,
                    child: Container(
                      width: 18,
                      height: 18,
                      color: const Color(0xFFFFFDF7),
                      child: Container(
                        margin: const EdgeInsets.all(3),
                        decoration: BoxDecoration(
                          border: Border.all(
                            color: const Color(0xFFA77C2A),
                            width: 1,
                          ),
                        ),
                      ),
                    ),
                  ),
                  Positioned(
                    bottom: 4,
                    left: 4,
                    child: Container(
                      width: 18,
                      height: 18,
                      color: const Color(0xFFFFFDF7),
                      child: Container(
                        margin: const EdgeInsets.all(3),
                        decoration: BoxDecoration(
                          border: Border.all(
                            color: const Color(0xFFA77C2A),
                            width: 1,
                          ),
                        ),
                      ),
                    ),
                  ),
                  Positioned(
                    bottom: 4,
                    right: 4,
                    child: Container(
                      width: 18,
                      height: 18,
                      color: const Color(0xFFFFFDF7),
                      child: Container(
                        margin: const EdgeInsets.all(3),
                        decoration: BoxDecoration(
                          border: Border.all(
                            color: const Color(0xFFA77C2A),
                            width: 1,
                          ),
                        ),
                      ),
                    ),
                  ),
                  if (revoked)
                    Center(
                      child: Transform.rotate(
                        angle: -0.35,
                        child: Container(
                          padding: const EdgeInsets.symmetric(
                            horizontal: 18,
                            vertical: 8,
                          ),
                          decoration: BoxDecoration(
                            border: Border.all(
                              color: const Color(0x66DC2626),
                              width: 4,
                            ),
                            borderRadius: BorderRadius.circular(4),
                          ),
                          child: const Text(
                            'ĐÃ THU HỒI',
                            style: TextStyle(
                              color: Color(0x66DC2626),
                              fontSize: 22,
                              fontWeight: FontWeight.w900,
                              letterSpacing: 2,
                            ),
                          ),
                        ),
                      ),
                    ),
                  Padding(
                    padding: const EdgeInsets.symmetric(
                      horizontal: 24,
                      vertical: 12,
                    ),
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        const Text(
                          'SPACEX - VNEDU',
                          style: TextStyle(
                            color: Color(0xFFA77C2A),
                            fontSize: 12,
                            fontWeight: FontWeight.w800,
                            letterSpacing: 3,
                          ),
                        ),
                        const SizedBox(height: 4),
                        const Text(
                          'CHỨNG NHẬN',
                          style: TextStyle(
                            color: Color(0xFF172B4D),
                            fontSize: 20,
                            fontWeight: FontWeight.w900,
                            letterSpacing: 3,
                          ),
                        ),
                        const Text(
                          'HOÀN THÀNH KHÓA HỌC',
                          style: TextStyle(
                            color: Color(0xFFA77C2A),
                            fontSize: 9,
                            fontWeight: FontWeight.w700,
                            letterSpacing: 1.5,
                          ),
                        ),
                        const SizedBox(height: 5),
                        Container(
                          width: 110,
                          height: 1,
                          color: const Color(0xFFD9BD7A),
                        ),
                        const SizedBox(height: 6),
                        const Text(
                          'Chứng nhận rằng',
                          style: TextStyle(
                            color: Color(0xFF526173),
                            fontSize: 10,
                            fontStyle: FontStyle.italic,
                          ),
                        ),
                        const SizedBox(height: 3),
                        Container(
                          width: double.infinity,
                          padding: const EdgeInsets.only(bottom: 4),
                          decoration: const BoxDecoration(
                            border: Border(
                              bottom: BorderSide(color: Color(0xFF172B4D)),
                            ),
                          ),
                          child: Text(
                            studentName,
                            textAlign: TextAlign.center,
                            style: const TextStyle(
                              color: Color(0xFF172B4D),
                              fontSize: 17,
                              fontWeight: FontWeight.w800,
                              fontStyle: FontStyle.italic,
                            ),
                          ),
                        ),
                        const SizedBox(height: 5),
                        const Text(
                          'đã hoàn thành toàn bộ chương trình',
                          style: TextStyle(
                            color: Color(0xFF526173),
                            fontSize: 9,
                          ),
                        ),
                        Text(
                          courseTitle,
                          textAlign: TextAlign.center,
                          maxLines: 2,
                          style: const TextStyle(
                            color: Color(0xFF172B4D),
                            fontSize: 12,
                            fontWeight: FontWeight.w800,
                          ),
                        ),
                        const Spacer(),
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            Expanded(
                              child: Column(
                                children: [
                                  Container(
                                    height: 1,
                                    margin: const EdgeInsets.only(bottom: 4),
                                    color: const Color(0xFF172B4D),
                                  ),
                                  Text(
                                    completedAt,
                                    style: const TextStyle(
                                      color: Color(0xFF172B4D),
                                      fontSize: 9,
                                      fontWeight: FontWeight.w700,
                                    ),
                                  ),
                                  const Text(
                                    'Ngày hoàn thành',
                                    style: TextStyle(
                                      color: Color(0xFF526173),
                                      fontSize: 7,
                                    ),
                                  ),
                                ],
                              ),
                            ),
                            const SizedBox(width: 14),
                            Container(
                              width: 38,
                              height: 38,
                              decoration: BoxDecoration(
                                shape: BoxShape.circle,
                                color: const Color(0xFF051430),
                                border: Border.all(
                                  color: const Color(0xFFA77C2A),
                                  width: 3,
                                ),
                              ),
                              clipBehavior: Clip.antiAlias,
                              child: Image.asset(
                                'assets/images/certificate-seal.png',
                                fit: BoxFit.cover,
                              ),
                            ),
                            const SizedBox(width: 14),
                            Expanded(
                              child: Column(
                                children: [
                                  Container(
                                    height: 1,
                                    margin: const EdgeInsets.only(bottom: 4),
                                    color: const Color(0xFF172B4D),
                                  ),
                                  const Text(
                                    'spaceX-VN Education',
                                    textAlign: TextAlign.center,
                                    style: TextStyle(
                                      color: Color(0xFF172B4D),
                                      fontSize: 8,
                                      fontWeight: FontWeight.w800,
                                    ),
                                  ),
                                  const Text(
                                    'Đại diện đơn vị đào tạo',
                                    textAlign: TextAlign.center,
                                    style: TextStyle(
                                      color: Color(0xFF526173),
                                      fontSize: 7,
                                    ),
                                  ),
                                ],
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: 3),
                        Text(
                          'Mã chứng nhận: $code',
                          style: const TextStyle(
                            color: Color(0xFF526173),
                            fontSize: 8,
                            letterSpacing: 0.4,
                          ),
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
