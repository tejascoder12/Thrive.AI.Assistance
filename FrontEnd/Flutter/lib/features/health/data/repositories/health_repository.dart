import '../../../../core/api/api_client.dart';
import '../models/health_models.dart';

class HealthRepository {
  HealthRepository(this._api);
  final ApiClient _api;

  Future<RunEntry> addRun({
    required double distanceKm,
    required int durationMinutes,
    int calories = 0,
    int steps = 0,
    DateTime? runDate,
  }) async {
    final data = await _api.post('/api/health/run', body: {
      'distanceKm': distanceKm,
      'durationMinutes': durationMinutes,
      'calories': calories,
      'steps': steps,
      'runDate': runDate?.toUtc().toIso8601String(),
    });
    return RunEntry.fromJson(data as Map<String, dynamic>);
  }

  Future<SleepEntry> addSleep({
    required DateTime sleepTime,
    required DateTime wakeTime,
    int qualityScore = 7,
  }) async {
    final data = await _api.post('/api/health/sleep', body: {
      'sleepTime': sleepTime.toUtc().toIso8601String(),
      'wakeTime': wakeTime.toUtc().toIso8601String(),
      'qualityScore': qualityScore,
    });
    return SleepEntry.fromJson(data as Map<String, dynamic>);
  }

  Future<List<RunEntry>> listRuns({DateTime? from, DateTime? to}) async {
    final data = await _api.get('/api/health/runs', query: {
      if (from != null) 'from': from.toUtc().toIso8601String(),
      if (to != null) 'to': to.toUtc().toIso8601String(),
    });
    return (data as List).map((e) => RunEntry.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<List<SleepEntry>> listSleeps({DateTime? from, DateTime? to}) async {
    final data = await _api.get('/api/health/sleeps', query: {
      if (from != null) 'from': from.toUtc().toIso8601String(),
      if (to != null) 'to': to.toUtc().toIso8601String(),
    });
    return (data as List).map((e) => SleepEntry.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<HealthSummary> getSummary({int days = 7}) async {
    final data = await _api.get('/api/health/summary', query: {'days': days});
    return HealthSummary.fromJson(data as Map<String, dynamic>);
  }

  Future<HealthRecommendation> getRecommendation() async {
    final data = await _api.get('/api/health/recommendation');
    return HealthRecommendation.fromJson(data as Map<String, dynamic>);
  }
}
