class ReminderEntry {
  ReminderEntry({
    required this.id,
    required this.title,
    required this.remindAt,
    required this.category,
    required this.isCompleted,
    required this.isTriggered,
    required this.createdAt,
    this.description,
    this.triggeredAt,
  });

  final int id;
  final String title;
  final String? description;
  final DateTime remindAt;
  final String category;
  final bool isCompleted;
  final bool isTriggered;
  final DateTime? triggeredAt;
  final DateTime createdAt;

  factory ReminderEntry.fromJson(Map<String, dynamic> j) => ReminderEntry(
        id: j['id'] as int,
        title: j['title'] as String,
        description: j['description'] as String?,
        remindAt: DateTime.parse(j['remindAt'] as String),
        category: (j['category'] ?? 'general') as String,
        isCompleted: (j['isCompleted'] ?? false) as bool,
        isTriggered: (j['isTriggered'] ?? false) as bool,
        triggeredAt: j['triggeredAt'] == null ? null : DateTime.parse(j['triggeredAt'] as String),
        createdAt: DateTime.parse(j['createdAt'] as String),
      );
}
