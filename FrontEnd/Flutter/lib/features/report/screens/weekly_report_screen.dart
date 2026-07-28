import 'package:fl_chart/fl_chart.dart';
import 'package:flutter/material.dart';
import 'package:flutter_markdown/flutter_markdown.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../shared/widgets/async_view.dart';
import '../../../shared/widgets/stat_card.dart';
import '../data/models/weekly_report_models.dart';
import '../providers/report_providers.dart';

class WeeklyReportScreen extends ConsumerWidget {
  const WeeklyReportScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final state = ref.watch(weeklyReportControllerProvider);
    final controller = ref.read(weeklyReportControllerProvider.notifier);

    return RefreshIndicator(
      onRefresh: controller.refresh,
      child: AsyncView<WeeklyReport?>(
        value: state,
        onRetry: controller.refresh,
        data: (report) => report == null
            ? EmptyState(
                icon: Icons.insights,
                message:
                    'No weekly report yet.\nGenerate one from your last 7 days of logs.',
                actionLabel: 'Generate now',
                onAction: controller.generate,
              )
            : _ReportBody(report: report, onRegenerate: () => controller.generate(force: true)),
      ),
    );
  }
}

class _ReportBody extends StatelessWidget {
  const _ReportBody({required this.report, required this.onRegenerate});
  final WeeklyReport report;
  final VoidCallback onRegenerate;

  @override
  Widget build(BuildContext context) {
    final s = report.stats;
    final range =
        '${DateFormat('MMM d').format(s.weekStartDate)} – ${DateFormat('MMM d').format(s.weekEndDate)}';
    final cross = MediaQuery.sizeOf(context).width >= 700 ? 4 : 2;

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        Row(
          children: [
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Weekly report',
                      style: Theme.of(context).textTheme.headlineSmall),
                  Text(range, style: Theme.of(context).textTheme.bodyMedium),
                ],
              ),
            ),
            IconButton(
              tooltip: 'Regenerate',
              icon: const Icon(Icons.refresh),
              onPressed: onRegenerate,
            ),
          ],
        ),
        const SizedBox(height: 12),
        GridView.count(
          shrinkWrap: true,
          physics: const NeverScrollableScrollPhysics(),
          crossAxisCount: cross,
          mainAxisSpacing: 12,
          crossAxisSpacing: 12,
          childAspectRatio: 1.2,
          children: [
            StatCard(
              icon: Icons.menu_book,
              title: 'Study',
              value: _fmtMin(s.totalStudyMinutes),
              subtitle: _delta(s.totalStudyMinutes - s.prevWeekStudyMinutes, 'min'),
            ),
            StatCard(
              icon: Icons.directions_run,
              title: 'Run',
              value: '${s.totalRunKm.toStringAsFixed(1)} km',
              subtitle: _delta(
                  double.parse((s.totalRunKm - s.prevWeekRunKm).toStringAsFixed(1)),
                  'km'),
            ),
            StatCard(
              icon: Icons.bedtime,
              title: 'Avg sleep',
              value: _fmtMin(s.averageSleepMinutes),
              subtitle: _delta(
                  s.averageSleepMinutes - s.prevWeekAverageSleepMinutes, 'min'),
            ),
            StatCard(
              icon: Icons.fastfood,
              title: 'Junk food',
              value: '${s.totalJunkCount}',
              subtitle: _delta(s.totalJunkCount - s.prevWeekJunkCount, '',
                  lowerIsBetter: true),
            ),
          ],
        ),
        const SizedBox(height: 16),
        _ChartCard(
          title: 'Study minutes per day',
          child: _StudyBarChart(stats: s),
        ),
        const SizedBox(height: 16),
        _ChartCard(
          title: 'Sleep per day (hours)',
          child: _SleepLineChart(stats: s),
        ),
        const SizedBox(height: 16),
        Text('AI analysis', style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 8),
        Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                MarkdownBody(data: report.analysis),
                const SizedBox(height: 8),
                Text(
                  'Generated ${DateFormat('MMM d, h:mm a').format(report.generatedAt.toLocal())}'
                  '${report.provider == 'rules' ? ' (offline summary)' : ''}',
                  style: Theme.of(context).textTheme.bodySmall,
                ),
              ],
            ),
          ),
        ),
        if (report.suggestions.isNotEmpty) ...[
          const SizedBox(height: 16),
          Text('Suggestions for next week',
              style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          Card(
            child: Column(
              children: [
                for (final sug in report.suggestions)
                  ListTile(
                    leading: Icon(_categoryIcon(sug.category),
                        color: _priorityColor(context, sug.priority)),
                    title: Text(sug.text),
                    subtitle: Text('${sug.category} • ${sug.priority} priority'),
                    dense: true,
                  ),
              ],
            ),
          ),
        ],
        if (s.goals.isNotEmpty) ...[
          const SizedBox(height: 16),
          Text('Goal progress', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                children: [for (final g in s.goals) _GoalRow(goal: g)],
              ),
            ),
          ),
        ],
        const SizedBox(height: 24),
      ],
    );
  }

  static String _fmtMin(int minutes) {
    if (minutes <= 0) return '—';
    final h = minutes ~/ 60;
    final m = minutes % 60;
    return h > 0 ? '${h}h ${m}m' : '${m}m';
  }

  static String _delta(num diff, String unit, {bool lowerIsBetter = false}) {
    if (diff == 0) return 'same as last week';
    final up = diff > 0;
    final arrow = up ? '▲' : '▼';
    final good = lowerIsBetter ? !up : up;
    return '$arrow ${diff.abs()} $unit vs last week ${good ? '👍' : ''}'.trim();
  }

  static IconData _categoryIcon(String category) {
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

  static Color _priorityColor(BuildContext context, String priority) {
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

class _GoalRow extends StatelessWidget {
  const _GoalRow({required this.goal});
  final GoalProgress goal;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 6, horizontal: 4),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  '${goal.category} — ${goal.currentValue.toStringAsFixed(goal.currentValue % 1 == 0 ? 0 : 1)}'
                  ' / ${goal.targetValue.toStringAsFixed(goal.targetValue % 1 == 0 ? 0 : 1)} ${goal.unit} (${goal.period})',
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

class _ChartCard extends StatelessWidget {
  const _ChartCard({required this.title, required this.child});
  final String title;
  final Widget child;

  @override
  Widget build(BuildContext context) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(title, style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 12),
            SizedBox(height: 180, child: child),
          ],
        ),
      ),
    );
  }
}

class _StudyBarChart extends StatelessWidget {
  const _StudyBarChart({required this.stats});
  final WeeklyStats stats;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final values = stats.studyMinutesPerDay;
    final maxY =
        (values.isEmpty ? 0 : values.reduce((a, b) => a > b ? a : b)).toDouble();

    return BarChart(
      BarChartData(
        maxY: maxY <= 0 ? 60 : maxY * 1.2,
        gridData: const FlGridData(show: false),
        borderData: FlBorderData(show: false),
        titlesData: FlTitlesData(
          topTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          rightTitles:
              const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          leftTitles:
              const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          bottomTitles: AxisTitles(
            sideTitles: SideTitles(
              showTitles: true,
              getTitlesWidget: (v, _) => Padding(
                padding: const EdgeInsets.only(top: 4),
                child: Text(
                  _label(v.toInt()),
                  style: Theme.of(context).textTheme.bodySmall,
                ),
              ),
            ),
          ),
        ),
        barGroups: [
          for (var i = 0; i < values.length; i++)
            BarChartGroupData(x: i, barRods: [
              BarChartRodData(
                toY: values[i].toDouble(),
                color: cs.primary,
                width: 18,
                borderRadius:
                    const BorderRadius.vertical(top: Radius.circular(4)),
              ),
            ]),
        ],
      ),
    );
  }

  String _label(int i) =>
      i >= 0 && i < stats.dayLabels.length ? stats.dayLabels[i] : '';
}

class _SleepLineChart extends StatelessWidget {
  const _SleepLineChart({required this.stats});
  final WeeklyStats stats;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final hours =
        stats.sleepMinutesPerDay.map((m) => m / 60.0).toList(growable: false);

    return LineChart(
      LineChartData(
        minY: 0,
        maxY: 12,
        gridData: const FlGridData(show: true, drawVerticalLine: false),
        borderData: FlBorderData(show: false),
        titlesData: FlTitlesData(
          topTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          rightTitles:
              const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          leftTitles: AxisTitles(
            sideTitles: SideTitles(
              showTitles: true,
              interval: 4,
              reservedSize: 28,
              getTitlesWidget: (v, _) => Text('${v.toInt()}h',
                  style: Theme.of(context).textTheme.bodySmall),
            ),
          ),
          bottomTitles: AxisTitles(
            sideTitles: SideTitles(
              showTitles: true,
              interval: 1,
              getTitlesWidget: (v, _) => Padding(
                padding: const EdgeInsets.only(top: 4),
                child: Text(
                  _label(v.toInt()),
                  style: Theme.of(context).textTheme.bodySmall,
                ),
              ),
            ),
          ),
        ),
        lineBarsData: [
          LineChartBarData(
            spots: [
              for (var i = 0; i < hours.length; i++)
                FlSpot(i.toDouble(), hours[i]),
            ],
            isCurved: true,
            color: cs.secondary,
            barWidth: 3,
            dotData: const FlDotData(show: true),
            belowBarData: BarAreaData(
              show: true,
              color: cs.secondary.withValues(alpha: 0.12),
            ),
          ),
        ],
      ),
    );
  }

  String _label(int i) =>
      i >= 0 && i < stats.dayLabels.length ? stats.dayLabels[i] : '';
}
