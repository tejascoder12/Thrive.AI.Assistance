class RunEntry {
  RunEntry({
    required this.id,
    required this.distanceKm,
    required this.durationMinutes,
    required this.calories,
    required this.steps,
    required this.runDate,
  });

  final int id;
  final double distanceKm;
  final int durationMinutes;
  final int calories;
  final int steps;
  final DateTime runDate;

  factory RunEntry.fromJson(Map<String, dynamic> j) => RunEntry(
        id: j['id'] as int,
        distanceKm: (j['distanceKm'] ?? 0).toDouble(),
        durationMinutes: (j['durationMinutes'] ?? 0) as int,
        calories: (j['calories'] ?? 0) as int,
        steps: (j['steps'] ?? 0) as int,
        runDate: DateTime.parse(j['runDate'] as String),
      );
}

class SleepEntry {
  SleepEntry({
    required this.id,
    required this.sleepTime,
    required this.wakeTime,
    required this.durationMinutes,
    required this.qualityScore,
  });

  final int id;
  final DateTime sleepTime;
  final DateTime wakeTime;
  final int durationMinutes;
  final int qualityScore;

  factory SleepEntry.fromJson(Map<String, dynamic> j) => SleepEntry(
        id: j['id'] as int,
        sleepTime: DateTime.parse(j['sleepTime'] as String),
        wakeTime: DateTime.parse(j['wakeTime'] as String),
        durationMinutes: (j['durationMinutes'] ?? 0) as int,
        qualityScore: (j['qualityScore'] ?? 0) as int,
      );
}

class HealthSummary {
  HealthSummary({
    required this.from,
    required this.to,
    required this.totalDistanceKm,
    required this.totalRunMinutes,
    required this.totalCalories,
    required this.totalSteps,
    required this.averageSleepMinutes,
    required this.averageSleepQuality,
    required this.runsCount,
    required this.sleepsCount,
  });

  final DateTime from;
  final DateTime to;
  final double totalDistanceKm;
  final int totalRunMinutes;
  final int totalCalories;
  final int totalSteps;
  final int averageSleepMinutes;
  final double averageSleepQuality;
  final int runsCount;
  final int sleepsCount;

  factory HealthSummary.fromJson(Map<String, dynamic> j) => HealthSummary(
        from: DateTime.parse(j['from'] as String),
        to: DateTime.parse(j['to'] as String),
        totalDistanceKm: (j['totalDistanceKm'] ?? 0).toDouble(),
        totalRunMinutes: (j['totalRunMinutes'] ?? 0) as int,
        totalCalories: (j['totalCalories'] ?? 0) as int,
        totalSteps: (j['totalSteps'] ?? 0) as int,
        averageSleepMinutes: (j['averageSleepMinutes'] ?? 0) as int,
        averageSleepQuality: (j['averageSleepQuality'] ?? 0).toDouble(),
        runsCount: (j['runsCount'] ?? 0) as int,
        sleepsCount: (j['sleepsCount'] ?? 0) as int,
      );
}

class HealthRecommendation {
  HealthRecommendation({required this.message, required this.tips});

  final String message;
  final List<String> tips;

  factory HealthRecommendation.fromJson(Map<String, dynamic> j) => HealthRecommendation(
        message: (j['message'] ?? '') as String,
        tips: ((j['tips'] as List?) ?? []).map((e) => e.toString()).toList(),
      );
}
