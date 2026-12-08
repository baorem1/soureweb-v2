import 'package:material_ui/material_ui.dart';

import 'features/auth/presentation/pages/auth_page.dart';
import 'core/theme/app_theme.dart';

class KhoaHocMobileApp extends StatelessWidget {
  const KhoaHocMobileApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'SpaceX-VN Academy',
      debugShowCheckedModeBanner: false,
      theme: AppTheme.light,
      home: const AuthPage(),
    );
  }
}
