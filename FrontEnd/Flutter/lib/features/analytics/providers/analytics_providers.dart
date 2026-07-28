import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/analytics_models.dart';

/// Selected period: today | week | month | year.
final analyticsPeriodProvider = StateProvider<String>((ref) => 'week');

final analyticsProvider = FutureProvider.autoDispose<AnalyticsData>((ref) async {
  final period = ref.watch(analyticsPeriodProvider);
  return ref.read(analyticsRepoProvider).get(period);
});
