import '../../../auth/data/models/auth_models.dart';
import '../../../reminder/data/models/reminder_models.dart';
import '../../../report/data/models/weekly_report_models.dart';

class Insight {
  Insight({
    required this.id,
    required this.category,
    required this.text,
    required this.priority,
    required this.generatedAt,
  });

  final int id;
  final String category;
  final String text;
  final String priority;
  final DateTime generatedAt;

  factory Insight.fromJson(Map<String, dynamic> j) => Insight(
        id: (j['id'] ?? 0) as int,
        category: (j['category'] ?? '') as String,
        text: (j['text'] ?? '') as String,
        priority: (j['priority'] ?? 'Medium') as String,
        generatedAt: DateTime.parse(j['generatedAt'] as String),
      );
}

class StudyStatsBlock {
  StudyStatsBlock({
    required this.todayMinutes,
    required this.weekMinutes,
    required this.averageFocus,
    this.topSubject,
  });

  final int todayMinutes;
  final int weekMinutes;
  final double averageFocus;
  final String? topSubject;

  factory StudyStatsBlock.fromJson(Map<String, dynamic> j) => StudyStatsBlock(
        todayMinutes: (j['todayMinutes'] ?? 0) as int,
        weekMinutes: (j['weekMinutes'] ?? 0) as int,
        averageFocus: (j['averageFocus'] ?? 0).toDouble(),
        topSubject: j['topSubject'] as String?,
      );
}

class SleepStatsBlock {
  SleepStatsBlock({
    required this.lastNightMinutes,
    required this.last7DayAverageMinutes,
    required this.averageQuality,
  });

  final int lastNightMinutes;
  final int last7DayAverageMinutes;
  final double averageQuality;

  factory SleepStatsBlock.fromJson(Map<String, dynamic> j) => SleepStatsBlock(
        lastNightMinutes: (j['lastNightMinutes'] ?? 0) as int,
        last7DayAverageMinutes: (j['last7DayAverageMinutes'] ?? 0) as int,
        averageQuality: (j['averageQuality'] ?? 0).toDouble(),
      );
}

class RunStatsBlock {
  RunStatsBlock({
    required this.todayKm,
    required this.weekKm,
    required this.todayCalories,
    required this.weekCalories,
  });

  final double todayKm;
  final double weekKm;
  final int todayCalories;
  final int weekCalories;

  factory RunStatsBlock.fromJson(Map<String, dynamic> j) => RunStatsBlock(
        todayKm: (j['todayKm'] ?? 0).toDouble(),
        weekKm: (j['weekKm'] ?? 0).toDouble(),
        todayCalories: (j['todayCalories'] ?? 0) as int,
        weekCalories: (j['weekCalories'] ?? 0) as int,
      );
}

class FoodStatsBlock {
  FoodStatsBlock({required this.todayCalories, required this.todayJunkCount});

  final int todayCalories;
  final int todayJunkCount;

  factory FoodStatsBlock.fromJson(Map<String, dynamic> j) => FoodStatsBlock(
        todayCalories: (j['todayCalories'] ?? 0) as int,
        todayJunkCount: (j['todayJunkCount'] ?? 0) as int,
      );
}

class DashboardData {
  DashboardData({
    required this.date,
    required this.user,
    required this.study,
    required this.sleep,
    required this.run,
    required this.food,
    required this.productivityScore,
    required this.aiRecommendations,
    required this.upcomingReminders,
    required this.insights,
    required this.goalProgress,
  });

  final DateTime date;
  final UserModel user;
  final StudyStatsBlock study;
  final SleepStatsBlock sleep;
  final RunStatsBlock run;
  final FoodStatsBlock food;
  final int productivityScore;
  final List<String> aiRecommendations;
  final List<ReminderEntry> upcomingReminders;
  final List<Insight> insights;
  final List<GoalProgress> goalProgress;

  factory DashboardData.fromJson(Map<String, dynamic> j) => DashboardData(
        date: DateTime.parse(j['date'] as String),
        user: UserModel.fromJson(j['user'] as Map<String, dynamic>),
        study: StudyStatsBlock.fromJson(j['study'] as Map<String, dynamic>),
        sleep: SleepStatsBlock.fromJson(j['sleep'] as Map<String, dynamic>),
        run: RunStatsBlock.fromJson(j['run'] as Map<String, dynamic>),
        food: FoodStatsBlock.fromJson(j['food'] as Map<String, dynamic>),
        productivityScore: (j['productivityScore'] ?? 0) as int,
        aiRecommendations:
            ((j['aiRecommendations'] as List?) ?? []).map((e) => e.toString()).toList(),
        upcomingReminders: ((j['upcomingReminders'] as List?) ?? [])
            .map((e) => ReminderEntry.fromJson(e as Map<String, dynamic>))
            .toList(),
        insights: ((j['insights'] as List?) ?? [])
            .map((e) => Insight.fromJson(e as Map<String, dynamic>))
            .toList(),
        goalProgress: ((j['goalProgress'] as List?) ?? [])
            .map((e) => GoalProgress.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}
