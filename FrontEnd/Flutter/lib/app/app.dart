import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/constants/app_constants.dart';
import '../features/auth/providers/auth_providers.dart';
import 'router.dart';
import 'theme.dart';

class AIAssistantApp extends ConsumerStatefulWidget {
  const AIAssistantApp({super.key});

  @override
  ConsumerState<AIAssistantApp> createState() => _AIAssistantAppState();
}

class _AIAssistantAppState extends ConsumerState<AIAssistantApp> {
  bool _bootstrapped = false;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) async {
      await ref.read(authControllerProvider.notifier).bootstrap();
      if (mounted) setState(() => _bootstrapped = true);
    });
  }

  @override
  Widget build(BuildContext context) {
    if (!_bootstrapped) {
      return const MaterialApp(
        home: Scaffold(body: Center(child: CircularProgressIndicator())),
      );
    }
    final router = buildRouter(ref);
    return MaterialApp.router(
      title: AppConstants.appName,
      theme: AppTheme.light(),
      darkTheme: AppTheme.dark(),
      themeMode: ThemeMode.system,
      routerConfig: router,
      debugShowCheckedModeBanner: false,
    );
  }
}
