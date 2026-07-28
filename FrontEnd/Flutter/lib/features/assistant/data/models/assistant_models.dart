class AssistantResult {
  AssistantResult({
    required this.intent,
    required this.reply,
    required this.provider,
    required this.model,
    required this.saved,
    this.entity,
    this.rawJson,
  });

  final String intent;
  final String reply;
  final String provider;
  final String model;
  final bool saved;
  final Map<String, dynamic>? entity;
  final String? rawJson;

  factory AssistantResult.fromJson(Map<String, dynamic> j) => AssistantResult(
        intent: (j['intent'] ?? 'unknown') as String,
        reply: (j['reply'] ?? '') as String,
        provider: (j['provider'] ?? '') as String,
        model: (j['model'] ?? '') as String,
        saved: (j['saved'] ?? false) as bool,
        entity: j['entity'] is Map<String, dynamic>
            ? j['entity'] as Map<String, dynamic>
            : null,
        rawJson: j['rawJson'] as String?,
      );
}

class AssistantStatus {
  AssistantStatus({
    required this.activeProvider,
    required this.ollamaAvailable,
    required this.groqConfigured,
  });

  final String activeProvider;
  final bool ollamaAvailable;
  final bool groqConfigured;

  factory AssistantStatus.fromJson(Map<String, dynamic> j) => AssistantStatus(
        activeProvider: (j['activeProvider'] ?? 'none') as String,
        ollamaAvailable: (j['ollamaAvailable'] ?? false) as bool,
        groqConfigured: (j['groqConfigured'] ?? false) as bool,
      );
}
