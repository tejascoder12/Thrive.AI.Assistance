import '../../../../core/api/api_client.dart';
import '../models/dashboard_models.dart';

class DashboardRepository {
  DashboardRepository(this._api);
  final ApiClient _api;

  Future<DashboardData> get() async {
    final data = await _api.get('/api/dashboard');
    return DashboardData.fromJson(data as Map<String, dynamic>);
  }
}
