import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../shared/widgets/async_view.dart';
import '../data/models/notification_models.dart';
import '../providers/notification_providers.dart';

class NotificationScreen extends ConsumerWidget {
  const NotificationScreen({super.key});

  IconData _iconForKind(String kind) {
    switch (kind) {
      case 'reminder':
        return Icons.alarm;
      case 'nudge':
        return Icons.bolt;
      case 'weekly_report':
        return Icons.insights;
      case 'ai':
        return Icons.auto_awesome;
      case 'system':
        return Icons.settings_suggest;
      default:
        return Icons.info_outline;
    }
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final state = ref.watch(notificationListControllerProvider);
    final ctrl = ref.read(notificationListControllerProvider.notifier);

    Future<void> act(NotificationItem n, String action, {int? snoozeMinutes}) async {
      try {
        final msg = await ctrl.act(n.id, action, snoozeMinutes: snoozeMinutes);
        if (context.mounted) {
          ScaffoldMessenger.of(context)
            ..hideCurrentSnackBar()
            ..showSnackBar(SnackBar(content: Text(msg)));
        }
      } catch (e) {
        if (context.mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text('Could not update: $e')),
          );
        }
      }
    }

    return Scaffold(
      appBar: AppBar(
        title: const Text('Notifications'),
        actions: [
          IconButton(
            tooltip: 'Mark all read',
            icon: const Icon(Icons.done_all),
            onPressed: () => ctrl.markAllRead(),
          ),
          IconButton(
            tooltip: 'Refresh',
            icon: const Icon(Icons.refresh),
            onPressed: () => ctrl.refresh(),
          ),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: ctrl.refresh,
        child: AsyncView<List<NotificationItem>>(
          value: state,
          onRetry: ctrl.refresh,
          data: (list) {
            if (list.isEmpty) {
              return ListView(
                children: const [
                  SizedBox(height: 80),
                  EmptyState(icon: Icons.notifications_none, message: 'No notifications yet.'),
                ],
              );
            }
            final df = DateFormat('MMM d, h:mm a');
            return ListView.builder(
              padding: const EdgeInsets.all(12),
              itemCount: list.length,
              itemBuilder: (_, i) {
                final n = list[i];
                final actionable = n.kind == 'reminder' || n.kind == 'nudge';
                return Dismissible(
                  key: ValueKey(n.id),
                  background: Container(
                    alignment: Alignment.centerRight,
                    padding: const EdgeInsets.symmetric(horizontal: 16),
                    color: Colors.red,
                    child: const Icon(Icons.delete, color: Colors.white),
                  ),
                  onDismissed: (_) => ctrl.delete(n.id),
                  child: Card(
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        ListTile(
                          onTap: n.isRead ? null : () => ctrl.markRead(n.id),
                          leading: CircleAvatar(
                            backgroundColor: n.isRead
                                ? Theme.of(context).colorScheme.surfaceContainerHighest
                                : Theme.of(context).colorScheme.primaryContainer,
                            child: Icon(_iconForKind(n.kind),
                                color: n.isRead
                                    ? Colors.grey
                                    : Theme.of(context).colorScheme.onPrimaryContainer),
                          ),
                          title: Text(
                            n.title,
                            style: TextStyle(
                              fontWeight: n.isRead ? FontWeight.w500 : FontWeight.w800,
                            ),
                          ),
                          subtitle: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              if (n.body.isNotEmpty) Text(n.body),
                              const SizedBox(height: 2),
                              Text(df.format(n.createdAt.toLocal()),
                                  style: TextStyle(
                                      fontSize: 11, color: Colors.grey.shade600)),
                            ],
                          ),
                          trailing: n.isRead
                              ? null
                              : const Icon(Icons.fiber_manual_record,
                                  size: 10, color: Color(0xFFEC4899)),
                        ),
                        if (actionable)
                          _NotificationActions(
                            isReminder: n.kind == 'reminder',
                            onAct: (action, {snoozeMinutes}) =>
                                act(n, action, snoozeMinutes: snoozeMinutes),
                          ),
                      ],
                    ),
                  ),
                );
              },
            );
          },
        ),
      ),
    );
  }
}

/// Quick reply buttons (Done/Yes, Snooze 10m/1h, Dismiss) for actionable
/// notifications. Calls POST /api/notification/{id}/action via the controller.
class _NotificationActions extends StatelessWidget {
  const _NotificationActions({required this.isReminder, required this.onAct});
  final bool isReminder;
  final Future<void> Function(String action, {int? snoozeMinutes}) onAct;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(left: 8, right: 8, bottom: 6),
      child: Wrap(
        spacing: 4,
        children: [
          TextButton.icon(
            onPressed: () => onAct(isReminder ? 'done' : 'yes'),
            icon: const Icon(Icons.check, size: 18),
            label: Text(isReminder ? 'Done' : 'Yes'),
          ),
          TextButton.icon(
            onPressed: () => onAct('snooze', snoozeMinutes: 10),
            icon: const Icon(Icons.snooze, size: 18),
            label: const Text('10 min'),
          ),
          TextButton.icon(
            onPressed: () => onAct('snooze', snoozeMinutes: 60),
            icon: const Icon(Icons.snooze, size: 18),
            label: const Text('1 hr'),
          ),
          TextButton.icon(
            onPressed: () => onAct('no'),
            icon: const Icon(Icons.close, size: 18),
            label: const Text('Dismiss'),
          ),
        ],
      ),
    );
  }
}
