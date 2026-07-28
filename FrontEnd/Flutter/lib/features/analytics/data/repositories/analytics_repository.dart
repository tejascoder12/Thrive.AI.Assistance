import '../../../../core/api/api_client.dart';
import '../models/analytics_models.dart';

class AnalyticsRepository {
  AnalyticsRepository(this._api);
  final ApiClient _api;

  /// period = today | week | month | year
  Future<AnalyticsData> get(String period) async {
    final data = await _api.get('/api/analytics', query: {'period': period});
    return AnalyticsData.fromJson(data as Map<String, dynamic>);
  }
}
