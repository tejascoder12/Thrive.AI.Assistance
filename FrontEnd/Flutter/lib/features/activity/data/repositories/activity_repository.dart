import '../../../../core/api/api_client.dart';
import '../models/activity_models.dart';

class ActivityRepository {
  ActivityRepository(this._api);
  final ApiClient _api;

  Future<ActivityResponse> create({
    required String type,
    required DateTime startTime,
    DateTime? endTime,
    String? device,
    String? notes,
  }) async {
    final data = await _api.post('/api/activity', body: {
      'type': type,
      'startTime': startTime.toUtc().toIso8601String(),
      'endTime': endTime?.toUtc().toIso8601String(),
      'device': device,
      'notes': notes,
    });
    return ActivityResponse.fromJson(data as Map<String, dynamic>);
  }

  Future<DailyActivity> getDaily({DateTime? date}) async {
    final data = await _api.get(
      '/api/activity/daily',
      query: {if (date != null) 'date': date.toUtc().toIso8601String()},
    );
    return DailyActivity.fromJson(data as Map<String, dynamic>);
  }

  Future<WeeklyActivity> getWeekly({DateTime? weekStart}) async {
    final data = await _api.get(
      '/api/activity/weekly',
      query: {if (weekStart != null) 'weekStart': weekStart.toUtc().toIso8601String()},
    );
    return WeeklyActivity.fromJson(data as Map<String, dynamic>);
  }

  Future<ProductivityScore> getProductivityScore({DateTime? date}) async {
    final data = await _api.get(
      '/api/activity/productivity-score',
      query: {if (date != null) 'date': date.toUtc().toIso8601String()},
    );
    return ProductivityScore.fromJson(data as Map<String, dynamic>);
  }
}
