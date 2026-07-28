import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/assistant_models.dart';

final assistantStatusProvider =
    FutureProvider.autoDispose<AssistantStatus>((ref) async {
  return ref.read(assistantRepoProvider).status();
});

class ChatMessage {
  ChatMessage.user(this.text)
      : isUser = true,
        result = null,
        error = null,
        loading = false;

  ChatMessage.assistant(this.result)
      : isUser = false,
        text = result?.reply ?? '',
        error = null,
        loading = false;

  ChatMessage.error(this.error)
      : isUser = false,
        text = '',
        result = null,
        loading = false;

  ChatMessage.loading()
      : isUser = false,
        text = '',
        result = null,
        error = null,
        loading = true;

  final bool isUser;
  final bool loading;
  final String text;
  final AssistantResult? result;
  final String? error;
}

class AssistantChatController extends StateNotifier<List<ChatMessage>> {
  AssistantChatController(this._ref) : super([]);

  final Ref _ref;
  String? _lastUserMessage;

  Future<void> send(String message) async {
    if (message.trim().isEmpty) return;
    _lastUserMessage = message;
    state = [...state, ChatMessage.user(message), ChatMessage.loading()];

    try {
      final res = await _ref.read(assistantRepoProvider).chat(message);
      // Replace loading placeholder with real response
      state = [...state.where((m) => !m.loading), ChatMessage.assistant(res)];
    } catch (e) {
      state = [...state.where((m) => !m.loading), ChatMessage.error(_friendly(e))];
    }
  }

  /// Re-sends the last user message after an error (drops the error bubble).
  Future<void> retryLast() async {
    final msg = _lastUserMessage;
    if (msg == null) return;
    state = [...state.where((m) => m.error == null)];
    await send(msg);
  }

  String _friendly(Object e) {
    final s = e.toString().replaceFirst('Exception: ', '');
    if (s.contains('reach server') || s.contains('SocketException') || s.contains('timeout')) {
      return "I couldn't reach the server. Check your connection and tap retry.";
    }
    return "Something went wrong: $s\nTap retry to try again.";
  }

  void clear() => state = [];
}

final assistantChatControllerProvider =
    StateNotifierProvider.autoDispose<AssistantChatController, List<ChatMessage>>(
        (ref) => AssistantChatController(ref));
