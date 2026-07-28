import '../../../../core/api/api_client.dart';
import '../models/weekly_report_models.dart';

class ReportRepository {
  ReportRepository(this._api);
  final ApiClient _api;

  /// Returns null when no report exists yet (backend replies 204).
  Future<WeeklyReport?> latest() async {
    final data = await _api.get('/api/reports/weekly/latest');
    if (data == null || data is! Map<String, dynamic>) return null;
    return WeeklyReport.fromJson(data);
  }

  Future<WeeklyReport> generate({bool force = false}) async {
    final data =
        await _api.post('/api/reports/weekly/generate?force=$force');
    return WeeklyReport.fromJson(data as Map<String, dynamic>);
  }
}
