class WeeklySuggestion {
  WeeklySuggestion({
    required this.category,
    required this.text,
    required this.priority,
  });

  final String category;
  final String text;
  final String priority;

  factory WeeklySuggestion.fromJson(Map<String, dynamic> j) => WeeklySuggestion(
        category: (j['category'] ?? 'Productivity') as String,
        text: (j['text'] ?? '') as String,
        priority: (j['priority'] ?? 'Medium') as String,
      );
}

class GoalProgress {
  GoalProgress({
    required this.goalId,
    required this.category,
    required this.targetValue,
    required this.unit,
    required this.period,
    required this.currentValue,
    required this.percentComplete,
    this.description,
  });

  final int goalId;
  final String category;
  final double targetValue;
  final String unit;
  final String period;
  final String? description;
  final double currentValue;
  final int percentComplete;

  factory GoalProgress.fromJson(Map<String, dynamic> j) => GoalProgress(
        goalId: (j['goalId'] ?? 0) as int,
        category: (j['category'] ?? '') as String,
        targetValue: (j['targetValue'] ?? 0).toDouble(),
        unit: (j['unit'] ?? '') as String,
        period: (j['period'] ?? 'daily') as String,
        description: j['description'] as String?,
        currentValue: (j['currentValue'] ?? 0).toDouble(),
        percentComplete: (j['percentComplete'] ?? 0) as int,
      );
}

class WeeklyStats {
  WeeklyStats({
    required this.weekStartDate,
    required this.weekEndDate,
    required this.dayLabels,
    required this.studyMinutesPerDay,
    required this.runKmPerDay,
    required this.sleepMinutesPerDay,
    required this.productivityScorePerDay,
    required this.totalStudyMinutes,
    required this.totalRunKm,
    required this.averageSleepMinutes,
    required this.totalJunkCount,
    required this.remindersCompleted,
    required this.remindersMissed,
    required this.averageProductivityScore,
    required this.prevWeekStudyMinutes,
    required this.prevWeekRunKm,
    required this.prevWeekAverageSleepMinutes,
    required this.prevWeekJunkCount,
    required this.goals,
    this.topSubject,
  });

  final DateTime weekStartDate;
  final DateTime weekEndDate;
  final List<String> dayLabels;
  final List<int> studyMinutesPerDay;
  final List<double> runKmPerDay;
  final List<int> sleepMinutesPerDay;
  final List<int> productivityScorePerDay;
  final int totalStudyMinutes;
  final double totalRunKm;
  final int averageSleepMinutes;
  final int totalJunkCount;
  final int remindersCompleted;
  final int remindersMissed;
  final int averageProductivityScore;
  final int prevWeekStudyMinutes;
  final double prevWeekRunKm;
  final int prevWeekAverageSleepMinutes;
  final int prevWeekJunkCount;
  final List<GoalProgress> goals;
  final String? topSubject;

  factory WeeklyStats.fromJson(Map<String, dynamic> j) => WeeklyStats(
        weekStartDate: DateTime.parse(j['weekStartDate'] as String),
        weekEndDate: DateTime.parse(j['weekEndDate'] as String),
        dayLabels: _strings(j['dayLabels']),
        studyMinutesPerDay: _ints(j['studyMinutesPerDay']),
        runKmPerDay: _doubles(j['runKmPerDay']),
        sleepMinutesPerDay: _ints(j['sleepMinutesPerDay']),
        productivityScorePerDay: _ints(j['productivityScorePerDay']),
        totalStudyMinutes: (j['totalStudyMinutes'] ?? 0) as int,
        totalRunKm: (j['totalRunKm'] ?? 0).toDouble(),
        averageSleepMinutes: (j['averageSleepMinutes'] ?? 0) as int,
        totalJunkCount: (j['totalJunkCount'] ?? 0) as int,
        remindersCompleted: (j['remindersCompleted'] ?? 0) as int,
        remindersMissed: (j['remindersMissed'] ?? 0) as int,
        averageProductivityScore: (j['averageProductivityScore'] ?? 0) as int,
        prevWeekStudyMinutes: (j['prevWeekStudyMinutes'] ?? 0) as int,
        prevWeekRunKm: (j['prevWeekRunKm'] ?? 0).toDouble(),
        prevWeekAverageSleepMinutes:
            (j['prevWeekAverageSleepMinutes'] ?? 0) as int,
        prevWeekJunkCount: (j['prevWeekJunkCount'] ?? 0) as int,
        goals: ((j['goals'] as List?) ?? [])
            .map((e) => GoalProgress.fromJson(e as Map<String, dynamic>))
            .toList(),
        topSubject: j['topSubject'] as String?,
      );

  static List<String> _strings(dynamic v) =>
      ((v as List?) ?? []).map((e) => e.toString()).toList();
  static List<int> _ints(dynamic v) =>
      ((v as List?) ?? []).map((e) => (e as num).toInt()).toList();
  static List<double> _doubles(dynamic v) =>
      ((v as List?) ?? []).map((e) => (e as num).toDouble()).toList();
}

class WeeklyReport {
  WeeklyReport({
    required this.id,
    required this.weekStartDate,
    required this.stats,
    required this.analysis,
    required this.suggestions,
    required this.provider,
    required this.generatedAt,
  });

  final int id;
  final DateTime weekStartDate;
  final WeeklyStats stats;
  final String analysis;
  final List<WeeklySuggestion> suggestions;
  final String provider;
  final DateTime generatedAt;

  factory WeeklyReport.fromJson(Map<String, dynamic> j) => WeeklyReport(
        id: (j['id'] ?? 0) as int,
        weekStartDate: DateTime.parse(j['weekStartDate'] as String),
        stats: WeeklyStats.fromJson(j['stats'] as Map<String, dynamic>),
        analysis: (j['analysis'] ?? '') as String,
        suggestions: ((j['suggestions'] as List?) ?? [])
            .map((e) => WeeklySuggestion.fromJson(e as Map<String, dynamic>))
            .toList(),
        provider: (j['provider'] ?? '') as String,
        generatedAt: DateTime.parse(j['generatedAt'] as String),
      );
}
