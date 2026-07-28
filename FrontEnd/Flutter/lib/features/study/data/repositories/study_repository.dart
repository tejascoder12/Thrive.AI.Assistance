import '../../../../core/api/api_client.dart';
import '../models/study_models.dart';

class StudyRepository {
  StudyRepository(this._api);
  final ApiClient _api;

  Future<StudySession> addSession({
    required String subject,
    String? topic,
    DateTime? sessionStart,
    DateTime? sessionEnd,
    int? durationMinutes,
    int focusScore = 5,
    String? notes,
  }) async {
    final data = await _api.post('/api/study/session', body: {
      'subject': subject,
      'topic': topic,
      'sessionStart': sessionStart?.toUtc().toIso8601String(),
      'sessionEnd': sessionEnd?.toUtc().toIso8601String(),
      'durationMinutes': durationMinutes,
      'focusScore': focusScore,
      'notes': notes,
    });
    return StudySession.fromJson(data as Map<String, dynamic>);
  }

  Future<List<StudySession>> listSessions({DateTime? from, DateTime? to}) async {
    final data = await _api.get(
      '/api/study/sessions',
      query: {
        if (from != null) 'from': from.toUtc().toIso8601String(),
        if (to != null) 'to': to.toUtc().toIso8601String(),
      },
    );
    return (data as List)
        .map((e) => StudySession.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<StudyAnalytics> getAnalytics() async {
    final data = await _api.get('/api/study/analytics');
    return StudyAnalytics.fromJson(data as Map<String, dynamic>);
  }

  Future<StudyRecommendation> getRecommendation() async {
    final data = await _api.get('/api/study/recommendation');
    return StudyRecommendation.fromJson(data as Map<String, dynamic>);
  }
}
