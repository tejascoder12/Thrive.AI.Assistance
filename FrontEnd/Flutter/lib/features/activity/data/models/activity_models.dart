class ActivityResponse {
  ActivityResponse({
    required this.id,
    required this.type,
    required this.startTime,
    required this.durationMinutes,
    this.endTime,
    this.device,
    this.notes,
  });

  final int id;
  final String type;
  final DateTime startTime;
  final DateTime? endTime;
  final int durationMinutes;
  final String? device;
  final String? notes;

  factory ActivityResponse.fromJson(Map<String, dynamic> j) => ActivityResponse(
        id: j['id'] as int,
        type: j['type'] as String,
        startTime: DateTime.parse(j['startTime'] as String),
        endTime: j['endTime'] == null ? null : DateTime.parse(j['endTime'] as String),
        durationMinutes: (j['durationMinutes'] ?? 0) as int,
        device: j['device'] as String?,
        notes: j['notes'] as String?,
      );
}

class ActivityTypeTotal {
  ActivityTypeTotal({required this.type, required this.totalMinutes, required this.count});

  final String type;
  final int totalMinutes;
  final int count;

  factory ActivityTypeTotal.fromJson(Map<String, dynamic> j) => ActivityTypeTotal(
        type: j['type'] as String,
        totalMinutes: (j['totalMinutes'] ?? 0) as int,
        count: (j['count'] ?? 0) as int,
      );
}

class DailyActivity {
  DailyActivity({
    required this.date,
    required this.totalMinutes,
    required this.byType,
    required this.activities,
  });

  final DateTime date;
  final int totalMinutes;
  final List<ActivityTypeTotal> byType;
  final List<ActivityResponse> activities;

  factory DailyActivity.fromJson(Map<String, dynamic> j) => DailyActivity(
        date: DateTime.parse(j['date'] as String),
        totalMinutes: (j['totalMinutes'] ?? 0) as int,
        byType: (j['byType'] as List? ?? [])
            .map((e) => ActivityTypeTotal.fromJson(e as Map<String, dynamic>))
            .toList(),
        activities: (j['activities'] as List? ?? [])
            .map((e) => ActivityResponse.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class DailyTotal {
  DailyTotal({required this.date, required this.totalMinutes});

  final DateTime date;
  final int totalMinutes;

  factory DailyTotal.fromJson(Map<String, dynamic> j) => DailyTotal(
        date: DateTime.parse(j['date'] as String),
        totalMinutes: (j['totalMinutes'] ?? 0) as int,
      );
}

class WeeklyActivity {
  WeeklyActivity({
    required this.weekStart,
    required this.weekEnd,
    required this.totalMinutes,
    required this.byType,
    required this.byDay,
  });

  final DateTime weekStart;
  final DateTime weekEnd;
  final int totalMinutes;
  final List<ActivityTypeTotal> byType;
  final List<DailyTotal> byDay;

  factory WeeklyActivity.fromJson(Map<String, dynamic> j) => WeeklyActivity(
        weekStart: DateTime.parse(j['weekStart'] as String),
        weekEnd: DateTime.parse(j['weekEnd'] as String),
        totalMinutes: (j['totalMinutes'] ?? 0) as int,
        byType: (j['byType'] as List? ?? [])
            .map((e) => ActivityTypeTotal.fromJson(e as Map<String, dynamic>))
            .toList(),
        byDay: (j['byDay'] as List? ?? [])
            .map((e) => DailyTotal.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class ProductivityScore {
  ProductivityScore({
    required this.date,
    required this.score,
    required this.studyMinutes,
    required this.runMinutes,
    required this.sleepMinutes,
    required this.distractingMinutes,
    required this.verdict,
  });

  final DateTime date;
  final int score;
  final int studyMinutes;
  final int runMinutes;
  final int sleepMinutes;
  final int distractingMinutes;
  final String verdict;

  factory ProductivityScore.fromJson(Map<String, dynamic> j) => ProductivityScore(
        date: DateTime.parse(j['date'] as String),
        score: (j['score'] ?? 0) as int,
        studyMinutes: (j['studyMinutes'] ?? 0) as int,
        runMinutes: (j['runMinutes'] ?? 0) as int,
        sleepMinutes: (j['sleepMinutes'] ?? 0) as int,
        distractingMinutes: (j['distractingMinutes'] ?? 0) as int,
        verdict: (j['verdict'] ?? '') as String,
      );
}
