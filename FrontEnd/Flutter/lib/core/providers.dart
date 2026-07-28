import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../features/activity/data/repositories/activity_repository.dart';
import '../features/assistant/data/repositories/assistant_repository.dart';
import '../features/auth/data/repositories/auth_repository.dart';
import '../features/dashboard/data/repositories/dashboard_repository.dart';
import '../features/food/data/repositories/food_repository.dart';
import '../features/health/data/repositories/health_repository.dart';
import '../features/notification/data/repositories/notification_repository.dart';
import '../features/reminder/data/repositories/reminder_repository.dart';
import '../features/report/data/repositories/report_repository.dart';
import '../features/profile/data/repositories/profile_repository.dart';
import '../features/analytics/data/repositories/analytics_repository.dart';
import '../features/gamification/data/repositories/gamification_repository.dart';
import '../features/goals/data/repositories/goal_repository.dart';
import '../features/study/data/repositories/study_repository.dart';
import 'api/api_client.dart';
import 'storage/token_storage.dart';

final tokenStorageProvider = Provider<TokenStorage>((ref) => TokenStorage());

final apiClientProvider = Provider<ApiClient>((ref) {
  return ApiClient(ref.read(tokenStorageProvider));
});

final authRepoProvider = Provider<AuthRepository>(
    (ref) => AuthRepository(ref.read(apiClientProvider)));

final activityRepoProvider = Provider<ActivityRepository>(
    (ref) => ActivityRepository(ref.read(apiClientProvider)));

final studyRepoProvider = Provider<StudyRepository>(
    (ref) => StudyRepository(ref.read(apiClientProvider)));

final healthRepoProvider = Provider<HealthRepository>(
    (ref) => HealthRepository(ref.read(apiClientProvider)));

final foodRepoProvider = Provider<FoodRepository>(
    (ref) => FoodRepository(ref.read(apiClientProvider)));

final reminderRepoProvider = Provider<ReminderRepository>(
    (ref) => ReminderRepository(ref.read(apiClientProvider)));

final dashboardRepoProvider = Provider<DashboardRepository>(
    (ref) => DashboardRepository(ref.read(apiClientProvider)));

final assistantRepoProvider = Provider<AssistantRepository>(
    (ref) => AssistantRepository(ref.read(apiClientProvider)));

final notificationRepoProvider = Provider<NotificationRepository>(
    (ref) => NotificationRepository(ref.read(apiClientProvider)));

final reportRepoProvider = Provider<ReportRepository>(
    (ref) => ReportRepository(ref.read(apiClientProvider)));

final profileRepoProvider = Provider<ProfileRepository>(
    (ref) => ProfileRepository(ref.read(apiClientProvider)));

final analyticsRepoProvider = Provider<AnalyticsRepository>(
    (ref) => AnalyticsRepository(ref.read(apiClientProvider)));

final gamificationRepoProvider = Provider<GamificationRepository>(
    (ref) => GamificationRepository(ref.read(apiClientProvider)));

final goalRepoProvider = Provider<GoalRepository>(
    (ref) => GoalRepository(ref.read(apiClientProvider)));
