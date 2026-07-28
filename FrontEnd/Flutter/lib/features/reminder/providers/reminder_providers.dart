import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers.dart';
import '../data/models/reminder_models.dart';

final allRemindersProvider =
    FutureProvider.autoDispose<List<ReminderEntry>>((ref) async {
  return ref.read(reminderRepoProvider).getAll();
});

final pendingRemindersProvider =
    FutureProvider.autoDispose<List<ReminderEntry>>((ref) async {
  return ref.read(reminderRepoProvider).getPending();
});
