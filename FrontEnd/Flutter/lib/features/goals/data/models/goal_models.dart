class Goal {
  Goal({
    required this.id,
    required this.category,
    required this.targetValue,
    required this.unit,
    required this.period,
    required this.isActive,
    this.description,
  });

  final int id;
  final String category;
  final double targetValue;
  final String unit;
  final String period;
  final String? description;
  final bool isActive;

  factory Goal.fromJson(Map<String, dynamic> j) => Goal(
        id: (j['id'] ?? 0) as int,
        category: (j['category'] ?? '') as String,
        targetValue: (j['targetValue'] as num?)?.toDouble() ?? 0,
        unit: (j['unit'] ?? '') as String,
        period: (j['period'] ?? 'daily') as String,
        description: j['description'] as String?,
        isActive: (j['isActive'] ?? true) as bool,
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
        targetValue: (j['targetValue'] as num?)?.toDouble() ?? 0,
        unit: (j['unit'] ?? '') as String,
        period: (j['period'] ?? 'daily') as String,
        description: j['description'] as String?,
        currentValue: (j['currentValue'] as num?)?.toDouble() ?? 0,
        percentComplete: (j['percentComplete'] ?? 0) as int,
      );
}
