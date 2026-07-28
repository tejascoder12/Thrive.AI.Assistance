import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/activity_models.dart';

final dailyActivityProvider =
    FutureProvider.autoDispose.family<DailyActivity, DateTime?>((ref, date) async {
  return ref.read(activityRepoProvider).getDaily(date: date);
});

final weeklyActivityProvider =
    FutureProvider.autoDispose<WeeklyActivity>((ref) async {
  return ref.read(activityRepoProvider).getWeekly();
});

final productivityScoreProvider =
    FutureProvider.autoDispose<ProductivityScore>((ref) async {
  return ref.read(activityRepoProvider).getProductivityScore();
});
