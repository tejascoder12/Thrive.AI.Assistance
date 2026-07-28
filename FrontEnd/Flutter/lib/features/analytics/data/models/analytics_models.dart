class CaloriePoint {
  CaloriePoint({required this.label, required this.consumed, required this.burned});
  final String label;
  final int consumed;
  final int burned;
  int get net => consumed - burned;

  factory CaloriePoint.fromJson(Map<String, dynamic> j) => CaloriePoint(
        label: (j['label'] ?? '') as String,
        consumed: (j['consumed'] ?? 0) as int,
        burned: (j['burned'] ?? 0) as int,
      );
}

class TrendPoint {
  TrendPoint({required this.label, required this.value});
  final String label;
  final double value;

  factory TrendPoint.fromJson(Map<String, dynamic> j) => TrendPoint(
        label: (j['label'] ?? '') as String,
        value: (j['value'] as num?)?.toDouble() ?? 0,
      );
}

class NamedTotal {
  NamedTotal({required this.name, required this.value});
  final String name;
  final double value;

  factory NamedTotal.fromJson(Map<String, dynamic> j) => NamedTotal(
        name: (j['name'] ?? '') as String,
        value: (j['value'] as num?)?.toDouble() ?? 0,
      );
}

class AnalyticsData {
  AnalyticsData({
    required this.period,
    required this.totalConsumed,
    required this.totalBurned,
    required this.netCalories,
    required this.totalStudyMinutes,
    required this.totalRunKm,
    required this.workoutSessions,
    required this.waterCount,
    required this.calorieSeries,
    required this.waterTrend,
    required this.weightTrend,
    required this.topActivities,
    this.mostActiveDay,
    this.topActivity,
    this.latestWeightKg,
    this.weightChangeKg,
  });

  final String period;
  final int totalConsumed;
  final int totalBurned;
  final int netCalories;
  final int totalStudyMinutes;
  final double totalRunKm;
  final int workoutSessions;
  final int waterCount;
  final List<CaloriePoint> calorieSeries;
  final List<TrendPoint> waterTrend;
  final List<TrendPoint> weightTrend;
  final List<NamedTotal> topActivities;
  final String? mostActiveDay;
  final String? topActivity;
  final double? latestWeightKg;
  final double? weightChangeKg;

  factory AnalyticsData.fromJson(Map<String, dynamic> j) => AnalyticsData(
        period: (j['period'] ?? 'week') as String,
        totalConsumed: (j['totalConsumed'] ?? 0) as int,
        totalBurned: (j['totalBurned'] ?? 0) as int,
        netCalories: (j['netCalories'] ?? 0) as int,
        totalStudyMinutes: (j['totalStudyMinutes'] ?? 0) as int,
        totalRunKm: (j['totalRunKm'] as num?)?.toDouble() ?? 0,
        workoutSessions: (j['workoutSessions'] ?? 0) as int,
        waterCount: (j['waterCount'] ?? 0) as int,
        calorieSeries: _list(j['calorieSeries'], CaloriePoint.fromJson),
        waterTrend: _list(j['waterTrend'], TrendPoint.fromJson),
        weightTrend: _list(j['weightTrend'], TrendPoint.fromJson),
        topActivities: _list(j['topActivities'], NamedTotal.fromJson),
        mostActiveDay: j['mostActiveDay'] as String?,
        topActivity: j['topActivity'] as String?,
        latestWeightKg: (j['latestWeightKg'] as num?)?.toDouble(),
        weightChangeKg: (j['weightChangeKg'] as num?)?.toDouble(),
      );

  static List<T> _list<T>(dynamic v, T Function(Map<String, dynamic>) f) =>
      ((v as List?) ?? []).map((e) => f(e as Map<String, dynamic>)).toList();
}
