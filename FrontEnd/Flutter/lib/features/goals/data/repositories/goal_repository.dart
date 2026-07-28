import '../../../../core/api/api_client.dart';
import '../models/goal_models.dart';

class GoalRepository {
  GoalRepository(this._api);
  final ApiClient _api;

  Future<List<Goal>> getAll() async {
    final data = await _api.get('/api/goal');
    return (data as List).map((e) => Goal.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<List<GoalProgress>> getProgress() async {
    final data = await _api.get('/api/goal/progress');
    return (data as List).map((e) => GoalProgress.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Goal> create({
    required String category,
    required double targetValue,
    required String unit,
    required String period,
    String? description,
  }) async {
    final data = await _api.post('/api/goal', body: {
      'category': category,
      'targetValue': targetValue,
      'unit': unit,
      'period': period,
      if (description != null) 'description': description,
    });
    return Goal.fromJson(data as Map<String, dynamic>);
  }

  Future<void> delete(int id) => _api.delete('/api/goal/$id');
}
