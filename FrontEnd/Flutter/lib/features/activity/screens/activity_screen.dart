import 'package:fl_chart/fl_chart.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/providers.dart';
import '../../../shared/widgets/async_view.dart';
import '../data/models/activity_models.dart';
import '../providers/activity_providers.dart';

class ActivityScreen extends ConsumerWidget {
  const ActivityScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final daily = ref.watch(dailyActivityProvider(null));
    final weekly = ref.watch(weeklyActivityProvider);

    return Scaffold(
      body: RefreshIndicator(
        onRefresh: () async {
          ref.invalidate(dailyActivityProvider);
          ref.invalidate(weeklyActivityProvider);
        },
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            Text('This week', style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            SizedBox(
              height: 220,
              child: AsyncView<WeeklyActivity>(
                value: weekly,
                onRetry: () => ref.invalidate(weeklyActivityProvider),
                data: (w) => _WeeklyChart(weekly: w),
              ),
            ),
            const SizedBox(height: 20),
            Text("Today's activities",
                style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            AsyncView<DailyActivity>(
              value: daily,
              onRetry: () => ref.invalidate(dailyActivityProvider),
              data: (d) {
                if (d.activities.isEmpty) {
                  return const EmptyState(
                    icon: Icons.timeline_outlined,
                    message: 'No activities logged today.',
                  );
                }
                return Column(
                  children: d.activities.map((a) => _ActivityTile(a)).toList(),
                );
              },
            ),
          ],
        ),
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _showCreateSheet(context, ref),
        icon: const Icon(Icons.add),
        label: const Text('Log activity'),
      ),
    );
  }

  void _showCreateSheet(BuildContext context, WidgetRef ref) {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      builder: (_) => Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: _ActivityForm(onSaved: () {
          ref.invalidate(dailyActivityProvider);
          ref.invalidate(weeklyActivityProvider);
        }),
      ),
    );
  }
}

class _ActivityTile extends StatelessWidget {
  const _ActivityTile(this.a);
  final ActivityResponse a;

  @override
  Widget build(BuildContext context) {
    final hh = DateFormat('h:mm a');
    return Card(
      child: ListTile(
        leading: CircleAvatar(
          backgroundColor:
              Theme.of(context).colorScheme.primaryContainer,
          child: Text(a.type.isNotEmpty ? a.type[0].toUpperCase() : '?'),
        ),
        title: Text(a.type),
        subtitle: Text(a.endTime == null
            ? '${hh.format(a.startTime.toLocal())} • ongoing'
            : '${hh.format(a.startTime.toLocal())} → ${hh.format(a.endTime!.toLocal())} • ${a.durationMinutes} min'),
        trailing: a.device == null ? null : Chip(label: Text(a.device!)),
      ),
    );
  }
}

class _WeeklyChart extends StatelessWidget {
  const _WeeklyChart({required this.weekly});
  final WeeklyActivity weekly;

  @override
  Widget build(BuildContext context) {
    final c = Theme.of(context).colorScheme;
    final maxY = weekly.byDay.fold<int>(0, (m, d) => d.totalMinutes > m ? d.totalMinutes : m);
    final axisMax = ((maxY / 60).ceilToDouble() * 60).clamp(60, 1440).toDouble();

    return BarChart(
      BarChartData(
        maxY: axisMax,
        barTouchData: BarTouchData(enabled: true),
        titlesData: FlTitlesData(
          rightTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          topTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
          leftTitles: AxisTitles(
            sideTitles: SideTitles(
              showTitles: true,
              reservedSize: 36,
              getTitlesWidget: (v, _) => Text('${v.toInt()}m',
                  style: Theme.of(context).textTheme.bodySmall),
            ),
          ),
          bottomTitles: AxisTitles(
            sideTitles: SideTitles(
              showTitles: true,
              getTitlesWidget: (v, _) {
                final i = v.toInt();
                if (i < 0 || i >= weekly.byDay.length) return const SizedBox();
                final d = weekly.byDay[i].date.toLocal();
                return Text(DateFormat('E').format(d),
                    style: Theme.of(context).textTheme.bodySmall);
              },
            ),
          ),
        ),
        gridData: const FlGridData(show: true),
        borderData: FlBorderData(show: false),
        barGroups: [
          for (var i = 0; i < weekly.byDay.length; i++)
            BarChartGroupData(x: i, barRods: [
              BarChartRodData(
                toY: weekly.byDay[i].totalMinutes.toDouble(),
                color: c.primary,
                width: 14,
                borderRadius: BorderRadius.circular(4),
              ),
            ]),
        ],
      ),
    );
  }
}

class _ActivityForm extends ConsumerStatefulWidget {
  const _ActivityForm({required this.onSaved});
  final VoidCallback onSaved;

  @override
  ConsumerState<_ActivityForm> createState() => _ActivityFormState();
}

class _ActivityFormState extends ConsumerState<_ActivityForm> {
  final _form = GlobalKey<FormState>();
  String _type = 'study';
  DateTime _start = DateTime.now().subtract(const Duration(hours: 1));
  DateTime _end = DateTime.now();
  final _notes = TextEditingController();
  bool _saving = false;

  static const _types = [
    'study', 'coding', 'reading', 'work', 'instagram',
    'youtube', 'social', 'sleep', 'run', 'other',
  ];

  @override
  void dispose() {
    _notes.dispose();
    super.dispose();
  }

  Future<DateTime?> _pickDateTime(DateTime initial) async {
    final d = await showDatePicker(
      context: context,
      initialDate: initial,
      firstDate: DateTime.now().subtract(const Duration(days: 30)),
      lastDate: DateTime.now().add(const Duration(days: 1)),
    );
    if (d == null || !mounted) return null;
    final t = await showTimePicker(context: context, initialTime: TimeOfDay.fromDateTime(initial));
    if (t == null) return null;
    return DateTime(d.year, d.month, d.day, t.hour, t.minute);
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    if (!_end.isAfter(_start)) {
      ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('End time must be after start time.')));
      return;
    }
    setState(() => _saving = true);
    try {
      await ref.read(activityRepoProvider).create(
            type: _type,
            startTime: _start,
            endTime: _end,
            notes: _notes.text.isEmpty ? null : _notes.text,
          );
      if (!mounted) return;
      Navigator.of(context).pop();
      widget.onSaved();
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
      }
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final df = DateFormat('MMM d, h:mm a');
    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 8, 16, 16),
      child: Form(
        key: _form,
        child: SingleChildScrollView(
          child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            const SizedBox(height: 8),
            Center(
              child: Container(
                width: 40,
                height: 4,
                decoration: BoxDecoration(
                  color: Theme.of(context).colorScheme.outlineVariant,
                  borderRadius: BorderRadius.circular(2),
                ),
              ),
            ),
            const SizedBox(height: 12),
            Text('Log activity', style: Theme.of(context).textTheme.titleLarge),
            const SizedBox(height: 16),
            DropdownButtonFormField<String>(
              value: _type,
              decoration: const InputDecoration(labelText: 'Type'),
              items: _types
                  .map((t) => DropdownMenuItem(value: t, child: Text(t)))
                  .toList(),
              onChanged: (v) => setState(() => _type = v ?? 'study'),
            ),
            const SizedBox(height: 12),
            ListTile(
              tileColor: Theme.of(context).colorScheme.surfaceContainerHighest,
              shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
              title: const Text('Start'),
              subtitle: Text(df.format(_start)),
              trailing: const Icon(Icons.edit),
              onTap: () async {
                final v = await _pickDateTime(_start);
                if (v != null) setState(() => _start = v);
              },
            ),
            const SizedBox(height: 8),
            ListTile(
              tileColor: Theme.of(context).colorScheme.surfaceContainerHighest,
              shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
              title: const Text('End'),
              subtitle: Text(df.format(_end)),
              trailing: const Icon(Icons.edit),
              onTap: () async {
                final v = await _pickDateTime(_end);
                if (v != null) setState(() => _end = v);
              },
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _notes,
              decoration: const InputDecoration(labelText: 'Notes (optional)'),
              maxLines: 2,
            ),
            const SizedBox(height: 16),
            FilledButton(
              onPressed: _saving ? null : _save,
              child: _saving
                  ? const SizedBox(height: 18, width: 18, child: CircularProgressIndicator(strokeWidth: 2))
                  : const Text('Save'),
            ),
          ],
          ),
        ),
      ),
    );
  }
}
