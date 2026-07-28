import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/health_models.dart';

final healthSummaryProvider =
    FutureProvider.autoDispose<HealthSummary>((ref) async {
  return ref.read(healthRepoProvider).getSummary(days: 7);
});

final runsProvider = FutureProvider.autoDispose<List<RunEntry>>((ref) async {
  return ref.read(healthRepoProvider).listRuns();
});

final sleepsProvider = FutureProvider.autoDispose<List<SleepEntry>>((ref) async {
  return ref.read(healthRepoProvider).listSleeps();
});

final healthRecommendationProvider =
    FutureProvider.autoDispose<HealthRecommendation>((ref) async {
  return ref.read(healthRepoProvider).getRecommendation();
});
