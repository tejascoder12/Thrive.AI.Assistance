import '../../../activity/data/models/activity_models.dart';

class StudySession {
  StudySession({
    required this.id,
    required this.subject,
    required this.sessionStart,
    required this.durationMinutes,
    required this.focusScore,
    this.topic,
    this.sessionEnd,
    this.notes,
  });

  final int id;
  final String subject;
  final String? topic;
  final DateTime sessionStart;
  final DateTime? sessionEnd;
  final int durationMinutes;
  final int focusScore;
  final String? notes;

  factory StudySession.fromJson(Map<String, dynamic> j) => StudySession(
        id: j['id'] as int,
        subject: j['subject'] as String,
        topic: j['topic'] as String?,
        sessionStart: DateTime.parse(j['sessionStart'] as String),
        sessionEnd: j['sessionEnd'] == null ? null : DateTime.parse(j['sessionEnd'] as String),
        durationMinutes: (j['durationMinutes'] ?? 0) as int,
        focusScore: (j['focusScore'] ?? 0) as int,
        notes: j['notes'] as String?,
      );
}

class StudySubjectTotal {
  StudySubjectTotal({
    required this.subject,
    required this.totalMinutes,
    required this.sessions,
    required this.averageFocus,
  });

  final String subject;
  final int totalMinutes;
  final int sessions;
  final double averageFocus;

  factory StudySubjectTotal.fromJson(Map<String, dynamic> j) => StudySubjectTotal(
        subject: j['subject'] as String,
        totalMinutes: (j['totalMinutes'] ?? 0) as int,
        sessions: (j['sessions'] ?? 0) as int,
        averageFocus: (j['averageFocus'] ?? 0).toDouble(),
      );
}

class StudyAnalytics {
  StudyAnalytics({
    required this.totalMinutes,
    required this.totalSessions,
    required this.averageFocus,
    required this.bySubject,
    required this.last7Days,
  });

  final int totalMinutes;
  final int totalSessions;
  final double averageFocus;
  final List<StudySubjectTotal> bySubject;
  final List<DailyTotal> last7Days;

  factory StudyAnalytics.fromJson(Map<String, dynamic> j) => StudyAnalytics(
        totalMinutes: (j['totalMinutes'] ?? 0) as int,
        totalSessions: (j['totalSessions'] ?? 0) as int,
        averageFocus: (j['averageFocus'] ?? 0).toDouble(),
        bySubject: (j['bySubject'] as List? ?? [])
            .map((e) => StudySubjectTotal.fromJson(e as Map<String, dynamic>))
            .toList(),
        last7Days: (j['last7Days'] as List? ?? [])
            .map((e) => DailyTotal.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class StudyRecommendation {
  StudyRecommendation({
    required this.message,
    required this.weakSubjects,
    required this.strongSubjects,
  });

  final String message;
  final List<String> weakSubjects;
  final List<String> strongSubjects;

  factory StudyRecommendation.fromJson(Map<String, dynamic> j) => StudyRecommendation(
        message: (j['message'] ?? '') as String,
        weakSubjects: ((j['weakSubjects'] as List?) ?? []).map((e) => e.toString()).toList(),
        strongSubjects: ((j['strongSubjects'] as List?) ?? []).map((e) => e.toString()).toList(),
      );
}
