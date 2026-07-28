import 'package:fl_chart/fl_chart.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../shared/widgets/async_view.dart';
import '../../../shared/widgets/stat_card.dart';
import '../data/models/analytics_models.dart';
import '../providers/analytics_providers.dart';

class AnalyticsScreen extends ConsumerWidget {
  const AnalyticsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final period = ref.watch(analyticsPeriodProvider);
    final data = ref.watch(analyticsProvider);

    return Scaffold(
      appBar: AppBar(title: const Text('Analytics')),
      body: Column(
        children: [
          _PeriodFilter(
            selected: period,
            onSelect: (p) => ref.read(analyticsPeriodProvider.notifier).state = p,
          ),
          Expanded(
            child: RefreshIndicator(
              onRefresh: () async => ref.invalidate(analyticsProvider),
              child: AsyncView<AnalyticsData>(
                value: data,
                onRetry: () => ref.invalidate(analyticsProvider),
                data: (a) => _Body(data: a),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _PeriodFilter extends StatelessWidget {
  const _PeriodFilter({required this.selected, required this.onSelect});
  final String selected;
  final ValueChanged<String> onSelect;

  static const _periods = ['today', 'week', 'month', 'year'];
  static const _labels = {'today': 'Today', 'week': 'Week', 'month': 'Month', 'year': 'Year'};

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.all(12),
      child: SegmentedButton<String>(
        segments: _periods
            .map((p) => ButtonSegment(value: p, label: Text(_labels[p]!)))
            .toList(),
        selected: {selected},
        onSelectionChanged: (s) => onSelect(s.first),
        showSelectedIcon: false,
      ),
    );
  }
}

class _Body extends StatelessWidget {
  const _Body({required this.data});
  final AnalyticsData data;

  @override
  Widget build(BuildContext context) {
    final hasData = data.totalConsumed > 0 || data.totalBurned > 0 ||
        data.calorieSeries.any((p) => p.consumed > 0 || p.burned > 0);
    if (!hasData) {
      return ListView(children: const [
        SizedBox(height: 80),
        EmptyState(icon: Icons.query_stats, message: 'No data for this period yet.\nLog food and activities to see analytics.'),
      ]);
    }

    final cross = MediaQuery.sizeOf(context).width >= 700 ? 4 : 2;
    final deficit = data.netCalories < 0;

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        // Headline net calories
        Card(
          color: deficit ? Colors.green.withValues(alpha: 0.12) : Colors.orange.withValues(alpha: 0.12),
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              children: [
                Text('${data.netCalories.abs()} kcal',
                    style: Theme.of(context).textTheme.headlineMedium),
                Text(deficit ? 'net deficit 🔥 (great for fat loss)' : 'net surplus (building)',
                    style: Theme.of(context).textTheme.bodyMedium),
                const SizedBox(height: 8),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                  children: [
                    _Mini(label: 'Consumed', value: '${data.totalConsumed}', color: Colors.orange),
                    _Mini(label: 'Burned', value: '${data.totalBurned}', color: Colors.green),
                  ],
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
          childAspectRatio: 1.2,
          children: [
            StatCard(icon: Icons.directions_run, title: 'Run', value: '${data.totalRunKm} km',
                subtitle: '${data.workoutSessions} workouts'),
            StatCard(icon: Icons.menu_book, title: 'Study', value: '${data.totalStudyMinutes} min'),
            StatCard(icon: Icons.water_drop, title: 'Water', value: '${data.waterCount}', subtitle: 'glasses'),
            StatCard(icon: Icons.monitor_weight, title: 'Weight',
                value: data.latestWeightKg == null ? '—' : '${data.latestWeightKg} kg',
                subtitle: data.weightChangeKg == null ? null
                    : '${data.weightChangeKg! >= 0 ? "+" : ""}${data.weightChangeKg} kg'),
          ],
        ),
        const SizedBox(height: 16),
        _ChartCard(
          title: 'Calories: consumed vs burned',
          child: _CalorieBarChart(series: data.calorieSeries),
        ),
        if (data.weightTrend.length >= 2) ...[
          const SizedBox(height: 16),
          _ChartCard(title: 'Weight trend (kg)', child: _WeightLineChart(points: data.weightTrend)),
        ],
        if (data.topActivities.isNotEmpty) ...[
          const SizedBox(height: 16),
          Text('Top activities', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 8),
          Card(
            child: Column(
              children: [
                for (final t in data.topActivities)
                  ListTile(
                    dense: true,
                    leading: const Icon(Icons.fitness_center),
                    title: Text(t.name),
                    trailing: Text('${t.value.toStringAsFixed(0)} min'),
                  ),
              ],
            ),
          ),
        ],
        if (data.mostActiveDay != null) ...[
          const SizedBox(height: 12),
          Card(
            child: ListTile(
              leading: const Icon(Icons.emoji_events, color: Colors.amber),
              title: const Text('Most active day'),
              subtitle: Text(data.mostActiveDay!),
            ),
          ),
        ],
        const SizedBox(height: 24),
      ],
    );
  }
}

class _Mini extends StatelessWidget {
  const _Mini({required this.label, required this.value, required this.color});
  final String label;
  final String value;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        Text(value, style: Theme.of(context).textTheme.titleLarge?.copyWith(color: color)),
        Text(label, style: Theme.of(context).textTheme.bodySmall),
      ],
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
            const SizedBox(height: 16),
            SizedBox(height: 200, child: child),
          ],
        ),
      ),
    );
  }
}

class _CalorieBarChart extends StatelessWidget {
  const _CalorieBarChart({required this.series});
  final List<CaloriePoint> series;

  @override
  Widget build(BuildContext context) {
    final maxY = series.fold<int>(0, (m, p) => [m, p.consumed, p.burned].reduce((a, b) => a > b ? a : b)).toDouble();
    return BarChart(
      BarChartData(
        maxY: maxY <= 0 ? 100 : maxY * 1.2,
        barTouchData: BarTouchData(
          enabled: true,
          touchTooltipData: BarTouchTooltipData(
            getTooltipItem: (group, gi, rod, ri) => BarTooltipItem(
              '${ri == 0 ? "Consumed" : "Burned"}\n${rod.toY.toInt()} kcal',
              const TextStyle(color: Colors.white, fontSize: 12),
            ),
          ),
        ),
        gridData: const FlGridData(show: false),
        borderData: FlBorderData(show: false),
        titlesData: FlTitlesData(
          topTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          rightTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          leftTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          bottomTitles: AxisTitles(
            sideTitles: SideTitles(
              showTitles: true,
              getTitlesWidget: (v, _) {
                final i = v.toInt();
                if (i < 0 || i >= series.length) return const SizedBox();
                return Padding(padding: const EdgeInsets.only(top: 4),
                    child: Text(series[i].label, style: Theme.of(context).textTheme.labelSmall));
              },
            ),
          ),
        ),
        barGroups: [
          for (var i = 0; i < series.length; i++)
            BarChartGroupData(x: i, barsSpace: 2, barRods: [
              BarChartRodData(toY: series[i].consumed.toDouble(), color: Colors.orange, width: 7,
                  borderRadius: const BorderRadius.vertical(top: Radius.circular(2))),
              BarChartRodData(toY: series[i].burned.toDouble(), color: Colors.green, width: 7,
                  borderRadius: const BorderRadius.vertical(top: Radius.circular(2))),
            ]),
        ],
      ),
    );
  }
}

class _WeightLineChart extends StatelessWidget {
  const _WeightLineChart({required this.points});
  final List<TrendPoint> points;

  @override
  Widget build(BuildContext context) {
    final cs = Theme.of(context).colorScheme;
    final values = points.map((p) => p.value).toList();
    final minV = values.reduce((a, b) => a < b ? a : b);
    final maxV = values.reduce((a, b) => a > b ? a : b);
    return LineChart(
      LineChartData(
        minY: (minV - 2).floorToDouble(),
        maxY: (maxV + 2).ceilToDouble(),
        lineTouchData: const LineTouchData(enabled: true),
        gridData: const FlGridData(show: true, drawVerticalLine: false),
        borderData: FlBorderData(show: false),
        titlesData: FlTitlesData(
          topTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          rightTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          leftTitles: AxisTitles(sideTitles: SideTitles(showTitles: true, reservedSize: 32,
              getTitlesWidget: (v, _) => Text(v.toInt().toString(), style: Theme.of(context).textTheme.labelSmall))),
          bottomTitles: AxisTitles(sideTitles: SideTitles(showTitles: true, interval: 1,
              getTitlesWidget: (v, _) {
                final i = v.toInt();
                if (i < 0 || i >= points.length) return const SizedBox();
                return Text(points[i].label, style: Theme.of(context).textTheme.labelSmall);
              })),
        ),
        lineBarsData: [
          LineChartBarData(
            spots: [for (var i = 0; i < values.length; i++) FlSpot(i.toDouble(), values[i])],
            isCurved: true, color: cs.secondary, barWidth: 3,
            dotData: const FlDotData(show: true),
            belowBarData: BarAreaData(show: true, color: cs.secondary.withValues(alpha: 0.12)),
          ),
        ],
      ),
    );
  }
}
