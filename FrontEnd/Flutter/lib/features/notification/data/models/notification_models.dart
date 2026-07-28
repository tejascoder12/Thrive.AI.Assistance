class NotificationItem {
  NotificationItem({
    required this.id,
    required this.title,
    required this.body,
    required this.kind,
    required this.isRead,
    required this.createdAt,
    this.relatedEntityType,
    this.relatedEntityId,
    this.readAt,
  });

  final int id;
  final String title;
  final String body;
  final String kind;
  final String? relatedEntityType;
  final int? relatedEntityId;
  final bool isRead;
  final DateTime createdAt;
  final DateTime? readAt;

  factory NotificationItem.fromJson(Map<String, dynamic> j) => NotificationItem(
        id: j['id'] as int,
        title: (j['title'] ?? '') as String,
        body: (j['body'] ?? '') as String,
        kind: (j['kind'] ?? 'info') as String,
        relatedEntityType: j['relatedEntityType'] as String?,
        relatedEntityId: j['relatedEntityId'] as int?,
        isRead: (j['isRead'] ?? false) as bool,
        createdAt: DateTime.parse(j['createdAt'] as String),
        readAt: j['readAt'] == null ? null : DateTime.parse(j['readAt'] as String),
      );
}
