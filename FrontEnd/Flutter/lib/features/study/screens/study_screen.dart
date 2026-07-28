import 'package:fl_chart/fl_chart.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';

import '../../../core/providers.dart';
import '../../../shared/widgets/async_view.dart';
import '../../../shared/widgets/stat_card.dart';
import '../data/models/study_models.dart';
import '../providers/study_providers.dart';

class StudyScreen extends ConsumerWidget {
  const StudyScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final analytics = ref.watch(studyAnalyticsProvider);
    final sessions = ref.watch(studySessionsProvider);
    final rec = ref.watch(studyRecommendationProvider);

    return Scaffold(
      body: RefreshIndicator(
        onRefresh: () async {
          ref.invalidate(studyAnalyticsProvider);
          ref.invalidate(studySessionsProvider);
          ref.invalidate(studyRecommendationProvider);
        },
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            AsyncView<StudyRecommendation>(
              value: rec,
              data: (r) => Card(
                color: Theme.of(context).colorScheme.primaryContainer,
                child: ListTile(
                  leading: Icon(Icons.lightbulb,
                      color: Theme.of(context).colorScheme.onPrimaryContainer),
                  title: Text(r.message),
                  subtitle: r.weakSubjects.isEmpty
                      ? null
                      : Text('Focus on: ${r.weakSubjects.join(", ")}'),
                ),
              ),
            ),
            const SizedBox(height: 12),
            AsyncView<StudyAnalytics>(
              value: analytics,
              onRetry: () => ref.invalidate(studyAnalyticsProvider),
              data: (a) => Column(
                children: [
                  GridView.count(
                    shrinkWrap: true,
                    physics: const NeverScrollableScrollPhysics(),
                    crossAxisCount: MediaQuery.sizeOf(context).width >= 700 ? 3 : 2,
                    mainAxisSpacing: 12,
                    crossAxisSpacing: 12,
                    childAspectRatio: 1.6,
                    children: [
                      StatCard(title: 'Total minutes', value: '${a.totalMinutes}'),
                      StatCard(title: 'Sessions', value: '${a.totalSessions}'),
                      StatCard(
                        title: 'Avg focus',
                        value: a.averageFocus.toStringAsFixed(1),
                        subtitle: '/ 10',
                      ),
                    ],
                  ),
                  const SizedBox(height: 16),
                  Text('Last 7 days', style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 8),
                  SizedBox(height: 200, child: _Last7Chart(analytics: a)),
                  const SizedBox(height: 20),
                  if (a.bySubject.isNotEmpty) ...[
                    Text('By subject', style: Theme.of(context).textTheme.titleMedium),
                    const SizedBox(height: 8),
                    Card(
                      child: Column(
                        children: [
                          for (final s in a.bySubject)
                            ListTile(
                              leading: const Icon(Icons.book),
                              title: Text(s.subject),
                              subtitle: Text(
                                  '${s.sessions} session${s.sessions == 1 ? '' : 's'} • focus ${s.averageFocus.toStringAsFixed(1)}'),
                              trailing: Text('${s.totalMinutes} min'),
                            ),
                        ],
                      ),
                    ),
                  ],
                ],
              ),
            ),
            const SizedBox(height: 20),
            Text('Recent sessions', style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            AsyncView<List<StudySession>>(
              value: sessions,
              data: (list) {
                if (list.isEmpty) {
                  return const EmptyState(
                    icon: Icons.menu_book_outlined,
                    message: 'No study sessions yet.',
                  );
                }
                final df = DateFormat('MMM d • h:mm a');
                return Column(
                  children: list
                      .take(10)
                      .map((s) => Card(
                            child: ListTile(
                              title: Text(s.subject),
                              subtitle: Text(
                                  '${s.topic ?? "-"} • ${df.format(s.sessionStart.toLocal())} • ${s.durationMinutes} min'),
                              trailing: Chip(label: Text('focus ${s.focusScore}')),
                            ),
                          ))
                      .toList(),
                );
              },
            ),
          ],
        ),
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _showAdd(context, ref),
        icon: const Icon(Icons.add),
        label: const Text('Add session'),
      ),
    );
  }

  void _showAdd(BuildContext context, WidgetRef ref) {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      builder: (_) => Padding(
        padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
        child: _AddSessionForm(onSaved: () {
          ref.invalidate(studyAnalyticsProvider);
          ref.invalidate(studySessionsProvider);
          ref.invalidate(studyRecommendationProvider);
        }),
      ),
    );
  }
}

class _Last7Chart extends StatelessWidget {
  const _Last7Chart({required this.analytics});
  final StudyAnalytics analytics;

  @override
  Widget build(BuildContext context) {
    final spots = <FlSpot>[
      for (var i = 0; i < analytics.last7Days.length; i++)
        FlSpot(i.toDouble(), analytics.last7Days[i].totalMinutes.toDouble()),
    ];
    final maxY = analytics.last7Days
        .map((d) => d.totalMinutes)
        .fold<int>(60, (m, v) => v > m ? v : m)
        .toDouble();

    return LineChart(
      LineChartData(
        minY: 0,
        maxY: maxY,
        gridData: const FlGridData(show: true),
        borderData: FlBorderData(show: false),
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
                if (i < 0 || i >= analytics.last7Days.length) {
                  return const SizedBox();
                }
                return Text(
                    DateFormat('E').format(analytics.last7Days[i].date.toLocal()),
                    style: Theme.of(context).textTheme.bodySmall);
              },
            ),
          ),
        ),
        lineBarsData: [
          LineChartBarData(
            spots: spots,
            isCurved: true,
            color: Theme.of(context).colorScheme.primary,
            barWidth: 3,
            dotData: const FlDotData(show: true),
            belowBarData: BarAreaData(
              show: true,
              color: Theme.of(context).colorScheme.primary.withValues(alpha: 0.18),
            ),
          ),
        ],
      ),
    );
  }
}

class _AddSessionForm extends ConsumerStatefulWidget {
  const _AddSessionForm({required this.onSaved});
  final VoidCallback onSaved;

  @override
  ConsumerState<_AddSessionForm> createState() => _AddSessionFormState();
}

class _AddSessionFormState extends ConsumerState<_AddSessionForm> {
  final _form = GlobalKey<FormState>();
  final _subject = TextEditingController();
  final _topic = TextEditingController();
  final _duration = TextEditingController(text: '60');
  final _notes = TextEditingController();
  int _focus = 7;
  bool _saving = false;

  @override
  void dispose() {
    _subject.dispose();
    _topic.dispose();
    _duration.dispose();
    _notes.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    setState(() => _saving = true);
    try {
      await ref.read(studyRepoProvider).addSession(
            subject: _subject.text.trim(),
            topic: _topic.text.isEmpty ? null : _topic.text.trim(),
            durationMinutes: int.tryParse(_duration.text),
            focusScore: _focus,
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
    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 16),
      child: Form(
        key: _form,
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
            Text('Add study session', style: Theme.of(context).textTheme.titleLarge),
            const SizedBox(height: 16),
            TextFormField(
              controller: _subject,
              decoration: const InputDecoration(labelText: 'Subject *'),
              validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _topic,
              decoration: const InputDecoration(labelText: 'Topic'),
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _duration,
              decoration: const InputDecoration(labelText: 'Duration (minutes) *'),
              keyboardType: TextInputType.number,
              validator: (v) {
                final n = int.tryParse(v ?? '');
                return (n == null || n <= 0) ? 'Enter a positive number' : null;
              },
            ),
            const SizedBox(height: 16),
            Text('Focus: $_focus / 10'),
            Slider(
              min: 0,
              max: 10,
              divisions: 10,
              value: _focus.toDouble(),
              onChanged: (v) => setState(() => _focus = v.toInt()),
            ),
            TextFormField(
              controller: _notes,
              decoration: const InputDecoration(labelText: 'Notes'),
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
