import '../../../../core/api/api_client.dart';
import '../models/notification_models.dart';

class NotificationRepository {
  NotificationRepository(this._api);
  final ApiClient _api;

  Future<List<NotificationItem>> getAll({bool unreadOnly = false}) async {
    final data = await _api.get('/api/notification', query: {
      if (unreadOnly) 'unreadOnly': 'true',
    });
    return (data as List)
        .map((e) => NotificationItem.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<int> getUnreadCount() async {
    final data = await _api.get('/api/notification/unread-count');
    return (data['count'] ?? 0) as int;
  }

  Future<void> markRead(int id) => _api.post('/api/notification/$id/read');
  Future<void> markAllRead() => _api.post('/api/notification/read-all');
  Future<void> delete(int id) => _api.delete('/api/notification/$id');

  Future<void> registerDeviceToken({
    required String token,
    required String platform,
    String? deviceName,
  }) =>
      _api.post('/api/notification/device-token', body: {
        'token': token,
        'platform': platform,
        'deviceName': deviceName,
      });

  Future<void> unregisterDeviceToken(String token) =>
      _api.raw.delete('/api/notification/device-token',
          data: {'token': token});

  /// Reports the user's response to a smart nudge so the backend can
  /// back off after repeated dismisses. <paramref name="response"/> is
  /// "dismissed" or "tapped".
  Future<void> nudgeResponse({required String nudgeKind, required String response}) =>
      _api.post('/api/notification/nudge-response',
          body: {'nudgeKind': nudgeKind, 'response': response});

  /// Replies to a notification from its action buttons (done / yes / no /
  /// snooze). Returns a short confirmation message from the backend.
  Future<String> action({
    required int id,
    required String action,
    int? snoozeMinutes,
  }) async {
    final data = await _api.post('/api/notification/$id/action', body: {
      'action': action,
      if (snoozeMinutes != null) 'snoozeMinutes': snoozeMinutes,
    });
    if (data is Map && data['message'] is String) return data['message'] as String;
    return 'Done';
  }
}
