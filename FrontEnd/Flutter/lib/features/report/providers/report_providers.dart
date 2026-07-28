import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/weekly_report_models.dart';

/// Latest weekly report; null when none has been generated yet.
final weeklyReportControllerProvider = AsyncNotifierProvider<
    WeeklyReportController, WeeklyReport?>(WeeklyReportController.new);

class WeeklyReportController extends AsyncNotifier<WeeklyReport?> {
  @override
  Future<WeeklyReport?> build() => ref.read(reportRepoProvider).latest();

  Future<void> refresh() async {
    state = const AsyncLoading();
    state = await AsyncValue.guard(() => ref.read(reportRepoProvider).latest());
  }

  /// Manually (re)generate this week's report.
  Future<void> generate({bool force = false}) async {
    state = const AsyncLoading();
    state = await AsyncValue.guard(
        () => ref.read(reportRepoProvider).generate(force: force));
  }
}
