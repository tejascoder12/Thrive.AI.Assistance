import '../../../../core/api/api_client.dart';
import '../models/assistant_models.dart';

class AssistantRepository {
  AssistantRepository(this._api);
  final ApiClient _api;

  Future<AssistantResult> chat(String message) async {
    final data = await _api.post('/api/assistant/chat', body: {'message': message});
    return AssistantResult.fromJson(data as Map<String, dynamic>);
  }

  Future<AssistantStatus> status() async {
    final data = await _api.get('/api/assistant/status');
    return AssistantStatus.fromJson(data as Map<String, dynamic>);
  }
}
