import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../../shared/widgets/async_view.dart';
import '../../../shared/widgets/stat_card.dart';
import '../../report/data/models/weekly_report_models.dart';
import '../data/models/dashboard_models.dart';
import '../providers/dashboard_providers.dart';
import '../widgets/productivity_gauge.dart';

class DashboardScreen extends ConsumerWidget {
  const DashboardScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final state = ref.watch(dashboardControllerProvider);
    final controller = ref.read(dashboardControllerProvider.notifier);

    return RefreshIndicator(
      onRefresh: controller.refresh,
      child: AsyncView<DashboardData>(
        value: state,
        onRetry: controller.refresh,
        data: (d) => _DashboardBody(data: d),
      ),
    );
  }
}

class _DashboardBody extends StatelessWidget {
  const _DashboardBody({required this.data});
  final DashboardData data;

  @override
  Widget build(BuildContext context) {
    final dateLabel = DateFormat('EEEE, MMM d').format(data.date.toLocal());
    final cross = MediaQuery.sizeOf(context).width >= 700 ? 4 : 2;

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        Text(dateLabel, style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 4),
        Text("Today's snapshot",
            style: Theme.of(context).textTheme.headlineSmall),
        const SizedBox(height: 16),
        Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              children: [
                ProductivityGauge(score: data.productivityScore),
                const SizedBox(height: 8),
                if (data.aiRecommendations.isNotEmpty)
                  Text(
                    data.aiRecommendations.first,
                    textAlign: TextAlign.center,
                    style: Theme.of(context).textTheme.bodyMedium,
                  ),
              ],
            ),
          ),
        ),
        const SizedBox(height: 16),
        GridView.count(
          shrinkWrap: true,
          physics: const NeverScrollableScrollPhysics(),
          crossAxisCount: cross,
          mainAxisSpacing: 12,
          crossAxisSpacing: 12,
          // Slightly taller cards so subtitle never overflows on small phones
          // (FittedBox in StatCard also shrinks the value if needed).
          childAspectRatio: 1.2,
          children: [
            StatCard(
              icon: Icons.menu_book,
              title: 'Study today',
              value: '${data.study.todayMinutes} min',
              subtitle: 'Week: ${data.study.weekMinutes} min',
            ),
            StatCard(
              icon: Icons.bedtime,
              title: 'Last sleep',
              value: _fmtHours(data.sleep.lastNightMinutes),
              subtitle: '7-day avg: ${_fmtHours(data.sleep.last7DayAverageMinutes)}',
            ),
            StatCard(
              icon: Icons.directions_run,
              title: 'Run today',
              value: '${data.run.todayKm.toStringAsFixed(1)} km',
              subtitle: 'Week: ${data.run.weekKm.toStringAsFixed(1)} km',
            ),
            StatCard(
              icon: Icons.restaurant,
              title: 'Calories today',
              value: '${data.food.todayCalories}',
              subtitle: 'Junk: ${data.food.todayJunkCount}',
            ),
          ],
        ),
        const SizedBox(height: 16),
        Card(
          child: ListTile(
            leading: const Icon(Icons.insights),
            title: const Text('Weekly report'),
            subtitle: const Text('AI analysis of your last 7 days + suggestions'),
            trailing: const Icon(Icons.chevron_right),
            onTap: () => context.go('/reports/weekly'),
          ),
        ),
        const SizedBox(height: 16),
        if (data.goalProgress.isNotEmpty) ...[
          Text('Goals', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                children: [
                  for (final g in data.goalProgress) _GoalProgressRow(goal: g),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),
        ],
        if (data.insights.isNotEmpty) ...[
          Text('AI insights', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                children: [
                  for (final ins in data.insights)
                    ListTile(
                      leading: Icon(_insightIcon(ins.category),
                          color: _priorityColor(ins.priority)),
                      title: Text(ins.text),
                      subtitle: Text('${ins.category} • ${ins.priority}'),
                      dense: true,
                    ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),
        ] else if (data.aiRecommendations.length > 1) ...[
          Text('AI insights', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                children: [
                  for (final r in data.aiRecommendations.skip(1))
                    ListTile(
                      leading: const Icon(Icons.lightbulb_outline),
                      title: Text(r),
                      dense: true,
                    ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),
        ],
        if (data.upcomingReminders.isNotEmpty) ...[
          Text('Upcoming reminders',
              style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          Card(
            child: Column(
              children: [
                for (final r in data.upcomingReminders)
                  ListTile(
                    leading: const Icon(Icons.alarm),
                    title: Text(r.title),
                    subtitle: Text(DateFormat('MMM d, h:mm a').format(r.remindAt.toLocal())),
                  ),
              ],
            ),
          ),
        ],
      ],
    );
  }

  String _fmtHours(int minutes) {
    if (minutes <= 0) return '—';
    final h = minutes ~/ 60;
    final m = minutes % 60;
    return '${h}h ${m}m';
  }

  static IconData _insightIcon(String category) {
    switch (category.toLowerCase()) {
      case 'study':
        return Icons.menu_book;
      case 'health':
        return Icons.directions_run;
      case 'sleep':
        return Icons.bedtime;
      case 'food':
        return Icons.restaurant;
      default:
        return Icons.lightbulb_outline;
    }
  }

  static Color _priorityColor(String priority) {
    switch (priority.toLowerCase()) {
      case 'high':
        return Colors.red.shade400;
      case 'low':
        return Colors.green.shade400;
      default:
        return Colors.amber.shade700;
    }
  }
}

class _GoalProgressRow extends StatelessWidget {
  const _GoalProgressRow({required this.goal});
  final GoalProgress goal;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    String fmt(double v) => v.toStringAsFixed(v % 1 == 0 ? 0 : 1);

    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 6, horizontal: 4),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  '${goal.category} — ${fmt(goal.currentValue)} / ${fmt(goal.targetValue)} ${goal.unit} (${goal.period})',
                  style: Theme.of(context).textTheme.bodyMedium,
                ),
              ),
              Text('${goal.percentComplete}%',
                  style: Theme.of(context).textTheme.labelLarge),
            ],
          ),
          const SizedBox(height: 4),
          LinearProgressIndicator(
            value: goal.percentComplete / 100,
            minHeight: 6,
            borderRadius: BorderRadius.circular(3),
            backgroundColor: cs.surfaceContainerHighest,
          ),
        ],
      ),
    );
  }
}
