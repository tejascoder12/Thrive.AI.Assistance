import '../../../../core/api/api_client.dart';
import '../models/gamification_models.dart';

class GamificationRepository {
  GamificationRepository(this._api);
  final ApiClient _api;

  Future<Gamification> get() async {
    final data = await _api.get('/api/gamification');
    return Gamification.fromJson(data as Map<String, dynamic>);
  }
}
