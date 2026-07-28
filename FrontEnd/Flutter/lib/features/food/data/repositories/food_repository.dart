import '../../../../core/api/api_client.dart';
import '../models/food_models.dart';

class FoodRepository {
  FoodRepository(this._api);
  final ApiClient _api;

  Future<FoodEntry> log({
    required String foodName,
    int quantity = 1,
    String mealType = 'snack',
    int calories = 0,
    bool? isJunk,
    DateTime? loggedAt,
  }) async {
    final data = await _api.post('/api/food/log', body: {
      'foodName': foodName,
      'quantity': quantity,
      'mealType': mealType,
      'calories': calories,
      'isJunk': isJunk,
      'loggedAt': loggedAt?.toUtc().toIso8601String(),
    });
    return FoodEntry.fromJson(data as Map<String, dynamic>);
  }

  Future<List<FoodEntry>> listLogs({DateTime? from, DateTime? to}) async {
    final data = await _api.get('/api/food/logs', query: {
      if (from != null) 'from': from.toUtc().toIso8601String(),
      if (to != null) 'to': to.toUtc().toIso8601String(),
    });
    return (data as List).map((e) => FoodEntry.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<NutritionSummary> getSummary({int days = 7}) async {
    final data = await _api.get('/api/food/summary', query: {'days': days});
    return NutritionSummary.fromJson(data as Map<String, dynamic>);
  }

  Future<FoodRecommendation> getRecommendation() async {
    final data = await _api.get('/api/food/recommendation');
    return FoodRecommendation.fromJson(data as Map<String, dynamic>);
  }
}
