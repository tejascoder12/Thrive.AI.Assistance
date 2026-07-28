import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../features/activity/screens/activity_screen.dart';
import '../features/assistant/screens/assistant_screen.dart';
import '../features/auth/providers/auth_providers.dart';
import '../features/auth/screens/login_screen.dart';
import '../features/auth/screens/register_screen.dart';
import '../features/dashboard/screens/dashboard_screen.dart';
import '../features/food/screens/food_screen.dart';
import '../features/health/screens/health_screen.dart';
import '../features/notification/screens/notification_screen.dart';
import '../features/reminder/screens/reminder_screen.dart';
import '../features/report/screens/weekly_report_screen.dart';
import '../features/profile/screens/profile_screen.dart';
import '../features/analytics/screens/analytics_screen.dart';
import '../features/goals/screens/goals_screen.dart';
import '../features/study/screens/study_screen.dart';
import 'shell.dart';

/// Latest GoRouter instance, so non-widget code (FCM notification taps) can
/// deep-link. Assigned each time [buildRouter] runs.
GoRouter? appRouter;

/// Navigate from anywhere (e.g. a notification tap) if the router is ready and
/// the user is past the auth gate.
void deepLinkTo(String route) {
  try {
    appRouter?.go(route);
  } catch (_) {}
}

GoRouter buildRouter(WidgetRef ref) {
  return appRouter = GoRouter(
    initialLocation: '/',
    refreshListenable: _AuthListenable(ref),
    redirect: (context, state) {
      final auth = ref.read(authControllerProvider);
      final loggedIn = auth.isAuthenticated;
      final isAuthRoute = state.matchedLocation == '/login' || state.matchedLocation == '/register';

      if (!loggedIn && !isAuthRoute) return '/login';
      if (loggedIn && isAuthRoute) return '/';
      return null;
    },
    routes: [
      GoRoute(path: '/login', builder: (_, __) => const LoginScreen()),
      GoRoute(path: '/register', builder: (_, __) => const RegisterScreen()),
      ShellRoute(
        builder: (_, __, child) => AppShell(child: child),
        routes: [
          GoRoute(path: '/', builder: (_, __) => const DashboardScreen()),
          GoRoute(path: '/assistant', builder: (_, __) => const AssistantScreen()),
          GoRoute(path: '/activity', builder: (_, __) => const ActivityScreen()),
          GoRoute(path: '/study', builder: (_, __) => const StudyScreen()),
          GoRoute(path: '/health', builder: (_, __) => const HealthScreen()),
          GoRoute(path: '/food', builder: (_, __) => const FoodScreen()),
          GoRoute(path: '/reminder', builder: (_, __) => const ReminderScreen()),
          GoRoute(path: '/notifications', builder: (_, __) => const NotificationScreen()),
          GoRoute(path: '/reports/weekly', builder: (_, __) => const WeeklyReportScreen()),
          GoRoute(path: '/profile', builder: (_, __) => const ProfileScreen()),
          GoRoute(path: '/analytics', builder: (_, __) => const AnalyticsScreen()),
          GoRoute(path: '/goals', builder: (_, __) => const GoalsScreen()),
        ],
      ),
    ],
  );
}

class _AuthListenable extends ChangeNotifier {
  _AuthListenable(this._ref) {
    _sub = _ref.listenManual(authControllerProvider, (_, __) => notifyListeners());
  }
  final WidgetRef _ref;
  late final ProviderSubscription _sub;

  @override
  void dispose() {
    _sub.close();
    super.dispose();
  }
}
