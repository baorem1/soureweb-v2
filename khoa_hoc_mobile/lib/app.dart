import 'package:material_ui/material_ui.dart';

import 'core/storage/auth_session_store.dart';
import 'features/auth/presentation/pages/auth_page.dart';
import 'core/theme/app_theme.dart';
import 'features/home/presentation/pages/home_page.dart';
import 'core/theme/theme_controller.dart';

class KhoaHocMobileApp extends StatefulWidget {
  const KhoaHocMobileApp({super.key});

  @override
  State<KhoaHocMobileApp> createState() => _KhoaHocMobileAppState();
}

class _KhoaHocMobileAppState extends State<KhoaHocMobileApp> {
  late final Future<Widget> _initialPage;

  @override
  void initState() {
    super.initState();
    _initialPage = _loadInitialPage();
    ThemeController.load();
  }

  Future<Widget> _loadInitialPage() async {
    final sessionStore = AuthSessionStore();
    final accessToken = await sessionStore.getAccessToken();
    final fullName = await sessionStore.getFullName();
    if (accessToken == null) return const AuthPage();
    return HomePage(fullName: fullName ?? 'Học viên', accessToken: accessToken);
  }

  @override
  Widget build(BuildContext context) {
    return ValueListenableBuilder<ThemeMode>(
      valueListenable: ThemeController.notMode,
      builder: (context, themeMode, _) {
        return MaterialApp(
          title: 'SpaceX-VN Academy',
          debugShowCheckedModeBanner: false,
          theme: AppTheme.light,
          darkTheme: AppTheme.dark,
          themeMode: themeMode,
          home: FutureBuilder<Widget>(
            future: _initialPage,
            builder: (context, snapshot) {
              if (snapshot.connectionState != ConnectionState.done) {
                return const Scaffold(
                  body: Center(child: CircularProgressIndicator()),
                );
              }
              return snapshot.data ?? const AuthPage();
            },
          ),
        );
      },
    );
  }
}
