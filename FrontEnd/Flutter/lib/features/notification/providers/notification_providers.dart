import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/notification_models.dart';

class NotificationListController
    extends StateNotifier<AsyncValue<List<NotificationItem>>> {
  NotificationListController(this._ref) : super(const AsyncValue.loading()) {
    refresh();
    _timer = Timer.periodic(const Duration(seconds: 30), (_) => refresh(silent: true));
  }

  final Ref _ref;
  Timer? _timer;

  Future<void> refresh({bool silent = false}) async {
    if (!silent) state = const AsyncValue.loading();
    try {
      final data = await _ref.read(notificationRepoProvider).getAll();
      state = AsyncValue.data(data);
    } catch (e, st) {
      if (!silent || state is! AsyncData) state = AsyncValue.error(e, st);
    }
  }

  Future<void> markRead(int id) async {
    await _ref.read(notificationRepoProvider).markRead(id);
    await refresh(silent: true);
  }

  Future<void> markAllRead() async {
    await _ref.read(notificationRepoProvider).markAllRead();
    await refresh(silent: true);
  }

  Future<void> delete(int id) async {
    await _ref.read(notificationRepoProvider).delete(id);
    await refresh(silent: true);
  }

  /// Replies to a notification (done / yes / no / snooze) and refreshes.
  /// Returns the backend's confirmation message (for a snackbar).
  Future<String> act(int id, String action, {int? snoozeMinutes}) async {
    final msg = await _ref
        .read(notificationRepoProvider)
        .action(id: id, action: action, snoozeMinutes: snoozeMinutes);
    await refresh(silent: true);
    return msg;
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }
}

final notificationListControllerProvider = StateNotifierProvider.autoDispose<
    NotificationListController, AsyncValue<List<NotificationItem>>>(
  (ref) => NotificationListController(ref),
);

/// Unread badge — polls every 20s, derived from the list controller when available.
final unreadCountProvider = StreamProvider.autoDispose<int>((ref) async* {
  while (true) {
    try {
      yield await ref.read(notificationRepoProvider).getUnreadCount();
    } catch (_) {
      yield 0;
    }
    await Future.delayed(const Duration(seconds: 20));
  }
});
