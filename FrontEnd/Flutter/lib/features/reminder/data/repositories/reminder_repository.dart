import '../../../../core/api/api_client.dart';
import '../models/reminder_models.dart';

class ReminderRepository {
  ReminderRepository(this._api);
  final ApiClient _api;

  Future<ReminderEntry> create({
    required String title,
    required DateTime remindAt,
    String? description,
    String category = 'general',
  }) async {
    final data = await _api.post('/api/reminder', body: {
      'title': title,
      'description': description,
      'remindAt': remindAt.toUtc().toIso8601String(),
      'category': category,
    });
    return ReminderEntry.fromJson(data as Map<String, dynamic>);
  }

  Future<ReminderEntry> update(
    int id, {
    String? title,
    String? description,
    DateTime? remindAt,
    String? category,
    bool? isCompleted,
  }) async {
    final data = await _api.put('/api/reminder/$id', body: {
      'title': title,
      'description': description,
      'remindAt': remindAt?.toUtc().toIso8601String(),
      'category': category,
      'isCompleted': isCompleted,
    });
    return ReminderEntry.fromJson(data as Map<String, dynamic>);
  }

  Future<void> delete(int id) => _api.delete('/api/reminder/$id');

  Future<List<ReminderEntry>> getAll() async {
    final data = await _api.get('/api/reminder');
    return (data as List)
        .map((e) => ReminderEntry.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<List<ReminderEntry>> getPending() async {
    final data = await _api.get('/api/reminder/pending');
    return (data as List)
        .map((e) => ReminderEntry.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<List<ReminderEntry>> triggerDue() async {
    final data = await _api.post('/api/reminder/trigger');
    return (data as List)
        .map((e) => ReminderEntry.fromJson(e as Map<String, dynamic>))
        .toList();
  }
}
