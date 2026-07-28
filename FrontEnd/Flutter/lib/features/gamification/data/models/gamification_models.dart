class StreakInfo {
  StreakInfo({
    required this.kind,
    required this.label,
    required this.current,
    required this.longest,
    required this.activeToday,
  });

  final String kind;
  final String label;
  final int current;
  final int longest;
  final bool activeToday;

  factory StreakInfo.fromJson(Map<String, dynamic> j) => StreakInfo(
        kind: (j['kind'] ?? '') as String,
        label: (j['label'] ?? '') as String,
        current: (j['current'] ?? 0) as int,
        longest: (j['longest'] ?? 0) as int,
        activeToday: (j['activeToday'] ?? false) as bool,
      );
}

class Achievement {
  Achievement({
    required this.code,
    required this.title,
    required this.description,
    required this.icon,
    required this.unlocked,
    required this.progress,
  });

  final String code;
  final String title;
  final String description;
  final String icon;
  final bool unlocked;
  final int progress;

  factory Achievement.fromJson(Map<String, dynamic> j) => Achievement(
        code: (j['code'] ?? '') as String,
        title: (j['title'] ?? '') as String,
        description: (j['description'] ?? '') as String,
        icon: (j['icon'] ?? '🏅') as String,
        unlocked: (j['unlocked'] ?? false) as bool,
        progress: (j['progress'] ?? 0) as int,
      );
}

class Gamification {
  Gamification({
    required this.level,
    required this.xp,
    required this.xpIntoLevel,
    required this.xpForNextLevel,
    required this.streaks,
    required this.achievements,
    required this.unlockedCount,
  });

  final int level;
  final int xp;
  final int xpIntoLevel;
  final int xpForNextLevel;
  final List<StreakInfo> streaks;
  final List<Achievement> achievements;
  final int unlockedCount;

  double get levelProgress =>
      xpForNextLevel <= 0 ? 0 : (xpIntoLevel / xpForNextLevel).clamp(0, 1);

  factory Gamification.fromJson(Map<String, dynamic> j) => Gamification(
        level: (j['level'] ?? 1) as int,
        xp: (j['xp'] ?? 0) as int,
        xpIntoLevel: (j['xpIntoLevel'] ?? 0) as int,
        xpForNextLevel: (j['xpForNextLevel'] ?? 100) as int,
        streaks: ((j['streaks'] as List?) ?? [])
            .map((e) => StreakInfo.fromJson(e as Map<String, dynamic>))
            .toList(),
        achievements: ((j['achievements'] as List?) ?? [])
            .map((e) => Achievement.fromJson(e as Map<String, dynamic>))
            .toList(),
        unlockedCount: (j['unlockedCount'] ?? 0) as int,
      );
}
