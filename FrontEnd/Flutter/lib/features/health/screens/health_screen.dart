import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/providers.dart';
import '../../../shared/widgets/async_view.dart';
import '../../../shared/widgets/stat_card.dart';
import '../data/models/health_models.dart';
import '../providers/health_providers.dart';

class HealthScreen extends ConsumerStatefulWidget {
  const HealthScreen({super.key});

  @override
  ConsumerState<HealthScreen> createState() => _HealthScreenState();
}

class _HealthScreenState extends ConsumerState<HealthScreen>
    with SingleTickerProviderStateMixin {
  late final TabController _tabs = TabController(length: 2, vsync: this);

  void _refreshAll() {
    ref.invalidate(healthSummaryProvider);
    ref.invalidate(runsProvider);
    ref.invalidate(sleepsProvider);
    ref.invalidate(healthRecommendationProvider);
  }

  @override
  void dispose() {
    _tabs.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final summary = ref.watch(healthSummaryProvider);
    final rec = ref.watch(healthRecommendationProvider);
    final runs = ref.watch(runsProvider);
    final sleeps = ref.watch(sleepsProvider);

    return Scaffold(
      body: RefreshIndicator(
        onRefresh: () async => _refreshAll(),
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            AsyncView<HealthRecommendation>(
              value: rec,
              data: (r) => Card(
                color: Theme.of(context).colorScheme.primaryContainer,
                child: ListTile(
                  leading: Icon(Icons.favorite,
                      color: Theme.of(context).colorScheme.onPrimaryContainer),
                  title: Text(r.message),
                ),
              ),
            ),
            const SizedBox(height: 12),
            AsyncView<HealthSummary>(
              value: summary,
              onRetry: () => ref.invalidate(healthSummaryProvider),
              data: (s) => GridView.count(
                shrinkWrap: true,
                physics: const NeverScrollableScrollPhysics(),
                crossAxisCount: MediaQuery.sizeOf(context).width >= 700 ? 4 : 2,
                mainAxisSpacing: 12,
                crossAxisSpacing: 12,
                childAspectRatio: 1.4,
                children: [
                  StatCard(
                    icon: Icons.directions_run,
                    title: 'Distance / 7d',
                    value: '${s.totalDistanceKm.toStringAsFixed(1)} km',
                    subtitle: '${s.runsCount} runs',
                  ),
                  StatCard(
                    icon: Icons.local_fire_department,
                    title: 'Calories / 7d',
                    value: '${s.totalCalories}',
                    subtitle: '${s.totalSteps} steps',
                  ),
                  StatCard(
                    icon: Icons.bedtime,
                    title: 'Avg sleep',
                    value: _fmtH(s.averageSleepMinutes),
                    subtitle: '${s.sleepsCount} nights',
                  ),
                  StatCard(
                    icon: Icons.star,
                    title: 'Sleep quality',
                    value: s.averageSleepQuality.toStringAsFixed(1),
                    subtitle: '/ 10',
                  ),
                ],
              ),
            ),
            const SizedBox(height: 16),
            TabBar(
              controller: _tabs,
              tabs: const [
                Tab(icon: Icon(Icons.directions_run), text: 'Runs'),
                Tab(icon: Icon(Icons.bedtime), text: 'Sleep'),
              ],
            ),
            const SizedBox(height: 8),
            SizedBox(
              height: 420,
              child: TabBarView(
                controller: _tabs,
                children: [
                  AsyncView<List<RunEntry>>(
                    value: runs,
                    data: (list) => list.isEmpty
                        ? const EmptyState(
                            icon: Icons.directions_run,
                            message: 'No runs logged yet.')
                        : ListView(
                            children: list
                                .take(20)
                                .map((r) => Card(
                                      child: ListTile(
                                        leading: const Icon(Icons.directions_run),
                                        title: Text(
                                            '${r.distanceKm.toStringAsFixed(2)} km in ${r.durationMinutes} min'),
                                        subtitle: Text(DateFormat('MMM d, h:mm a').format(r.runDate.toLocal())),
                                        trailing: Text('${r.calories} kcal'),
                                      ),
                                    ))
                                .toList()),
                  ),
                  AsyncView<List<SleepEntry>>(
                    value: sleeps,
                    data: (list) => list.isEmpty
                        ? const EmptyState(
                            icon: Icons.bedtime, message: 'No sleep logged yet.')
                        : ListView(
                            children: list
                                .take(20)
                                .map((s) => Card(
                                      child: ListTile(
                                        leading: const Icon(Icons.bedtime),
                                        title: Text(_fmtH(s.durationMinutes)),
                                        subtitle: Text(
                                            '${DateFormat('MMM d, h:mm a').format(s.sleepTime.toLocal())} → ${DateFormat('h:mm a').format(s.wakeTime.toLocal())}'),
                                        trailing: Chip(label: Text('Q ${s.qualityScore}')),
                                      ),
                                    ))
                                .toList()),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _showAdd(context),
        icon: const Icon(Icons.add),
        label: const Text('Log'),
      ),
    );
  }

  void _showAdd(BuildContext context) {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      builder: (_) => Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: _LogForm(initialTab: _tabs.index, onSaved: _refreshAll),
      ),
    );
  }

  String _fmtH(int min) {
    if (min <= 0) return '—';
    return '${min ~/ 60}h ${min % 60}m';
  }
}

class _LogForm extends ConsumerStatefulWidget {
  const _LogForm({required this.initialTab, required this.onSaved});
  final int initialTab;
  final VoidCallback onSaved;

  @override
  ConsumerState<_LogForm> createState() => _LogFormState();
}

class _LogFormState extends ConsumerState<_LogForm> {
  late int _tab = widget.initialTab;
  bool _saving = false;

  // Run
  final _distance = TextEditingController(text: '3.0');
  final _duration = TextEditingController(text: '25');
  final _calories = TextEditingController(text: '200');
  final _steps = TextEditingController(text: '4000');

  // Sleep
  DateTime _sleepTime = DateTime.now().subtract(const Duration(hours: 8));
  DateTime _wakeTime = DateTime.now();
  int _quality = 7;

  @override
  void dispose() {
    _distance.dispose();
    _duration.dispose();
    _calories.dispose();
    _steps.dispose();
    super.dispose();
  }

  Future<DateTime?> _pick(DateTime initial) async {
    final d = await showDatePicker(
        context: context,
        initialDate: initial,
        firstDate: DateTime.now().subtract(const Duration(days: 30)),
        lastDate: DateTime.now().add(const Duration(days: 1)));
    if (d == null || !mounted) return null;
    final t = await showTimePicker(context: context, initialTime: TimeOfDay.fromDateTime(initial));
    if (t == null) return null;
    return DateTime(d.year, d.month, d.day, t.hour, t.minute);
  }

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      if (_tab == 0) {
        await ref.read(healthRepoProvider).addRun(
              distanceKm: double.tryParse(_distance.text) ?? 0,
              durationMinutes: int.tryParse(_duration.text) ?? 0,
              calories: int.tryParse(_calories.text) ?? 0,
              steps: int.tryParse(_steps.text) ?? 0,
            );
      } else {
        if (!_wakeTime.isAfter(_sleepTime)) {
          throw Exception('Wake time must be after sleep time.');
        }
        await ref.read(healthRepoProvider).addSleep(
              sleepTime: _sleepTime,
              wakeTime: _wakeTime,
              qualityScore: _quality,
            );
      }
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
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 16),
      child: SingleChildScrollView(
        child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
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
          SegmentedButton<int>(
            segments: const [
              ButtonSegment(value: 0, label: Text('Run'), icon: Icon(Icons.directions_run)),
              ButtonSegment(value: 1, label: Text('Sleep'), icon: Icon(Icons.bedtime)),
            ],
            selected: {_tab},
            onSelectionChanged: (s) => setState(() => _tab = s.first),
          ),
          const SizedBox(height: 16),
          if (_tab == 0) ...[
            TextField(
              controller: _distance,
              decoration: const InputDecoration(labelText: 'Distance (km)'),
              keyboardType: TextInputType.number,
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _duration,
              decoration: const InputDecoration(labelText: 'Duration (minutes)'),
              keyboardType: TextInputType.number,
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _calories,
              decoration: const InputDecoration(labelText: 'Calories'),
              keyboardType: TextInputType.number,
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _steps,
              decoration: const InputDecoration(labelText: 'Steps'),
              keyboardType: TextInputType.number,
            ),
          ] else ...[
            ListTile(
              tileColor: Theme.of(context).colorScheme.surfaceContainerHighest,
              shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
              title: const Text('Sleep'),
              subtitle: Text(df.format(_sleepTime)),
              trailing: const Icon(Icons.edit),
              onTap: () async {
                final v = await _pick(_sleepTime);
                if (v != null) setState(() => _sleepTime = v);
              },
            ),
            const SizedBox(height: 8),
            ListTile(
              tileColor: Theme.of(context).colorScheme.surfaceContainerHighest,
              shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
              title: const Text('Wake'),
              subtitle: Text(df.format(_wakeTime)),
              trailing: const Icon(Icons.edit),
              onTap: () async {
                final v = await _pick(_wakeTime);
                if (v != null) setState(() => _wakeTime = v);
              },
            ),
            const SizedBox(height: 12),
            Text('Quality: $_quality / 10'),
            Slider(
              min: 0,
              max: 10,
              divisions: 10,
              value: _quality.toDouble(),
              onChanged: (v) => setState(() => _quality = v.toInt()),
            ),
          ],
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
    );
  }
}
