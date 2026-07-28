import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/food_models.dart';

final foodLogsProvider =
    FutureProvider.autoDispose<List<FoodEntry>>((ref) async {
  return ref.read(foodRepoProvider).listLogs();
});

final nutritionSummaryProvider =
    FutureProvider.autoDispose<NutritionSummary>((ref) async {
  return ref.read(foodRepoProvider).getSummary(days: 7);
});

final foodRecommendationProvider =
    FutureProvider.autoDispose<FoodRecommendation>((ref) async {
  return ref.read(foodRepoProvider).getRecommendation();
});
