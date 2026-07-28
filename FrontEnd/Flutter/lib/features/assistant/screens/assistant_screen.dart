import 'package:flutter/material.dart';
import 'package:flutter_markdown/flutter_markdown.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../data/models/assistant_models.dart';
import '../providers/assistant_providers.dart';

class AssistantScreen extends ConsumerStatefulWidget {
  const AssistantScreen({super.key});

  @override
  ConsumerState<AssistantScreen> createState() => _AssistantScreenState();
}

class _AssistantScreenState extends ConsumerState<AssistantScreen> {
  final _controller = TextEditingController();
  final _scroll = ScrollController();

  static const _suggestions = [
    'I ran 5 km in 30 min',
    'I studied OOPs for 90 minutes, focus 8',
    'Slept from 11pm to 7am',
    'Ate a chicken biryani for lunch',
    'Remind me to drink water in 1 hour',
    'I drank a glass of water',
    'My goal is to study 2 hours daily',
  ];

  @override
  void dispose() {
    _controller.dispose();
    _scroll.dispose();
    super.dispose();
  }

  Future<void> _send([String? override]) async {
    final text = (override ?? _controller.text).trim();
    if (text.isEmpty) return;
    _controller.clear();
    await ref.read(assistantChatControllerProvider.notifier).send(text);
    if (_scroll.hasClients) {
      _scroll.animateTo(
        _scroll.position.maxScrollExtent + 200,
        duration: const Duration(milliseconds: 250),
        curve: Curves.easeOut,
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final messages = ref.watch(assistantChatControllerProvider);
    final status = ref.watch(assistantStatusProvider);

    return Scaffold(
      body: Column(
        children: [
          status.when(
            data: (s) => _StatusBar(status: s),
            loading: () => const LinearProgressIndicator(),
            error: (_, __) => const SizedBox.shrink(),
          ),
          if (messages.isEmpty)
            Expanded(child: _EmptyHint(suggestions: _suggestions, onTap: _send))
          else
            Expanded(
              child: ListView.builder(
                controller: _scroll,
                padding: const EdgeInsets.all(16),
                itemCount: messages.length,
                itemBuilder: (_, i) => _Bubble(
                  message: messages[i],
                  onRetry: () => ref
                      .read(assistantChatControllerProvider.notifier)
                      .retryLast(),
                ),
              ),
            ),
          _InputBar(controller: _controller, onSend: _send),
        ],
      ),
    );
  }
}

class _StatusBar extends StatelessWidget {
  const _StatusBar({required this.status});
  final AssistantStatus status;

  @override
  Widget build(BuildContext context) {
    final isOllama = status.activeProvider == 'ollama';
    final isGroq = status.activeProvider == 'groq';
    final isNone = status.activeProvider == 'none';

    final color = isOllama
        ? Colors.green
        : isGroq
            ? Colors.blue
            : Colors.red;
    final label = isOllama
        ? 'Local Ollama'
        : isGroq
            ? 'Cloud Groq'
            : 'No AI provider available';

    return Material(
      color: color.withValues(alpha: 0.12),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
        child: Row(
          children: [
            Container(
              width: 8,
              height: 8,
              decoration: BoxDecoration(color: color, shape: BoxShape.circle),
            ),
            const SizedBox(width: 8),
            Text(label, style: Theme.of(context).textTheme.bodySmall),
            const Spacer(),
            if (isNone) ...[
              const Icon(Icons.warning_amber, size: 16, color: Colors.red),
              const SizedBox(width: 4),
              Text('Start Ollama or set Groq key',
                  style: Theme.of(context).textTheme.bodySmall),
            ],
          ],
        ),
      ),
    );
  }
}

class _EmptyHint extends StatelessWidget {
  const _EmptyHint({required this.suggestions, required this.onTap});

  final List<String> suggestions;
  final ValueChanged<String> onTap;

  @override
  Widget build(BuildContext context) {
    return ListView(
      padding: const EdgeInsets.all(24),
      children: [
        const SizedBox(height: 40),
        Icon(Icons.auto_awesome,
            size: 64, color: Theme.of(context).colorScheme.primary),
        const SizedBox(height: 16),
        Text(
          'Just tell me what you did',
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.headlineSmall,
        ),
        const SizedBox(height: 4),
        Text(
          "I'll figure out the right log and save it.",
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodyMedium,
        ),
        const SizedBox(height: 32),
        Text('Try one:',
            textAlign: TextAlign.center,
            style: Theme.of(context).textTheme.titleSmall),
        const SizedBox(height: 12),
        Wrap(
          alignment: WrapAlignment.center,
          spacing: 8,
          runSpacing: 8,
          children: [
            for (final s in suggestions)
              ActionChip(label: Text(s), onPressed: () => onTap(s)),
          ],
        ),
      ],
    );
  }
}

class _Bubble extends StatelessWidget {
  const _Bubble({required this.message, this.onRetry});
  final ChatMessage message;
  final VoidCallback? onRetry;

  @override
  Widget build(BuildContext context) {
    if (message.loading) {
      return const Padding(
        padding: EdgeInsets.symmetric(vertical: 8),
        child: Row(children: [
          SizedBox(width: 16),
          SizedBox(
            height: 16,
            width: 16,
            child: CircularProgressIndicator(strokeWidth: 2),
          ),
          SizedBox(width: 12),
          Text('Thinking…'),
        ]),
      );
    }

    final cs = Theme.of(context).colorScheme;
    final isUser = message.isUser;

    if (message.error != null) {
      return Padding(
        padding: const EdgeInsets.symmetric(vertical: 6),
        child: Align(
          alignment: Alignment.centerLeft,
          child: Card(
            color: cs.errorContainer,
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisSize: MainAxisSize.min,
                children: [
                  Text(message.error!,
                      style: TextStyle(color: cs.onErrorContainer)),
                  if (onRetry != null) ...[
                    const SizedBox(height: 8),
                    Align(
                      alignment: Alignment.centerRight,
                      child: TextButton.icon(
                        onPressed: onRetry,
                        icon: const Icon(Icons.refresh, size: 18),
                        label: const Text('Retry'),
                      ),
                    ),
                  ],
                ],
              ),
            ),
          ),
        ),
      );
    }

    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 6),
      child: Align(
        alignment: isUser ? Alignment.centerRight : Alignment.centerLeft,
        child: ConstrainedBox(
          constraints: BoxConstraints(maxWidth: MediaQuery.sizeOf(context).width * 0.85),
          child: Card(
            color: isUser ? cs.primary : cs.surfaceContainerHighest,
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisSize: MainAxisSize.min,
                children: [
                  if (isUser)
                    Text(
                      message.text,
                      style: TextStyle(color: cs.onPrimary),
                    )
                  else
                    MarkdownBody(
                      data: message.text,
                      shrinkWrap: true,
                      styleSheet: MarkdownStyleSheet.fromTheme(Theme.of(context))
                          .copyWith(p: Theme.of(context).textTheme.bodyMedium),
                    ),
                  if (!isUser && message.result != null) ...[
                    const SizedBox(height: 8),
                    _ResultMeta(result: message.result!),
                  ],
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _ResultMeta extends StatelessWidget {
  const _ResultMeta({required this.result});
  final AssistantResult result;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Wrap(
      spacing: 6,
      runSpacing: 6,
      children: [
        Chip(
          visualDensity: VisualDensity.compact,
          label: Text(result.intent, style: const TextStyle(fontSize: 11)),
          backgroundColor: cs.tertiaryContainer,
          side: BorderSide.none,
        ),
        if (result.saved)
          Chip(
            visualDensity: VisualDensity.compact,
            avatar: const Icon(Icons.check, size: 14),
            label: const Text('saved', style: TextStyle(fontSize: 11)),
            backgroundColor: Colors.green.withValues(alpha: 0.2),
            side: BorderSide.none,
          ),
        Chip(
          visualDensity: VisualDensity.compact,
          label: Text('${result.provider} • ${result.model}',
              style: const TextStyle(fontSize: 11)),
          side: BorderSide.none,
        ),
      ],
    );
  }
}

class _InputBar extends StatelessWidget {
  const _InputBar({required this.controller, required this.onSend});
  final TextEditingController controller;
  final ValueChanged<String?> onSend;

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      top: false,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(12, 8, 12, 12),
        child: Row(
          children: [
            Expanded(
              child: TextField(
                controller: controller,
                textInputAction: TextInputAction.send,
                onSubmitted: onSend,
                decoration: const InputDecoration(
                  hintText: 'Tell me what you did…',
                  prefixIcon: Icon(Icons.auto_awesome),
                ),
                maxLines: 3,
                minLines: 1,
              ),
            ),
            const SizedBox(width: 8),
            FilledButton(
              onPressed: () => onSend(null),
              style: FilledButton.styleFrom(
                shape: const CircleBorder(),
                padding: const EdgeInsets.all(16),
              ),
              child: const Icon(Icons.send),
            ),
          ],
        ),
      ),
    );
  }
}
