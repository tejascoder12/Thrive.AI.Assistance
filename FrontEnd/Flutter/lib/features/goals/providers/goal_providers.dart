import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/goal_models.dart';

final goalProgressProvider = FutureProvider.autoDispose<List<GoalProgress>>((ref) async {
  return ref.read(goalRepoProvider).getProgress();
});
